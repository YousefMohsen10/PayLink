import concurrent.futures
import hashlib
import hmac
import json
import os
import subprocess
import sys
import threading
import time
import unittest
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
from urllib.error import HTTPError, URLError
from urllib.request import Request, urlopen

ROOT = Path(__file__).resolve().parents[2]
SERVICES = {
    "ElectroCo": ("mock-billers/ElectroCo/ElectroCo.csproj", "http://127.0.0.1:5101"),
    "AquaCo": ("mock-billers/AquaCo/AquaCo.csproj", "http://127.0.0.1:5102"),
    "TopUpNet": ("mock-billers/TopUpNet/TopUpNet.csproj", "http://127.0.0.1:5103"),
    "SmsGateway": ("mock-billers/SmsGateway/SmsGateway.csproj", "http://127.0.0.1:5104"),
}
CALLBACK_SECRET = "integration-test-secret"
ELECTROCO_V2_SECRET = "electroco-v2-integration-secret"
callback_events = []
callback_lock = threading.Lock()
callback_event = threading.Event()
callback_failures_remaining = 0


class CallbackHandler(BaseHTTPRequestHandler):
    def do_POST(self):
        global callback_failures_remaining
        length = int(self.headers.get("Content-Length", "0"))
        body = self.rfile.read(length)
        signature = self.headers.get("X-TopUpNet-Signature", "")
        expected = hmac.new(CALLBACK_SECRET.encode(), body, hashlib.sha256).hexdigest()
        with callback_lock:
            callback_events.append((body, signature, hmac.compare_digest(signature, expected)))
            should_fail = callback_failures_remaining > 0
            if should_fail:
                callback_failures_remaining -= 1
        self.send_response(503 if should_fail else 200)
        self.end_headers()
        callback_event.set()

    def log_message(self, format, *args):
        return


def request(method, url, payload=None, timeout=20):
    data = None if payload is None else json.dumps(payload).encode()
    req = Request(url, data=data, method=method, headers={"Content-Type": "application/json"})
    try:
        with urlopen(req, timeout=timeout) as response:
            return response.status, response.read()
    except HTTPError as error:
        return error.code, error.read()


def request_raw(method, url, body=b"", headers=None, timeout=20):
    req = Request(url, data=body if method.upper() != "GET" else None, method=method,
                  headers=headers or {})
    try:
        with urlopen(req, timeout=timeout) as response:
            return response.status, response.read()
    except HTTPError as error:
        return error.code, error.read()


def wait_for_health(base_url, process, timeout=45):
    deadline = time.time() + timeout
    while time.time() < deadline:
        if process.poll() is not None:
            raise RuntimeError(f"Service exited before becoming healthy: {base_url}")
        try:
            status, _ = request("GET", base_url + "/health", timeout=2)
            if status == 200:
                return
        except (URLError, TimeoutError, OSError):
            pass
        time.sleep(0.5)
    raise TimeoutError(f"Service did not become healthy: {base_url}")


class MockBillerIntegrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.processes = []
        envs = {
            "ElectroCo": {"ELECTROCO_V2_HMAC_SECRET": ELECTROCO_V2_SECRET},
            "AquaCo": {"AQUACO_FAST_MODE": "true"},
            "TopUpNet": {
                "TOPUPNET_CALLBACK_SECRET": CALLBACK_SECRET,
                "TOPUPNET_PROCESSING_DELAY_SECONDS": "1",
                "TOPUPNET_CALLBACK_MAX_ATTEMPTS": "3",
                "TOPUPNET_CALLBACK_RETRY_DELAY_MS": "100",
            },
            "SmsGateway": {},
        }
        for name, (project, base_url) in SERVICES.items():
            env = os.environ.copy()
            env.update(envs[name])
            env["ASPNETCORE_URLS"] = base_url
            process = subprocess.Popen(
                ["dotnet", "run", "--no-build", "--configuration", "Release", "--project", str(ROOT / project)],
                cwd=ROOT, env=env, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL
            )
            cls.processes.append(process)
            wait_for_health(base_url, process)

        cls.callback_server = ThreadingHTTPServer(("127.0.0.1", 5199), CallbackHandler)
        cls.callback_thread = threading.Thread(target=cls.callback_server.serve_forever, daemon=True)
        cls.callback_thread.start()

    @classmethod
    def tearDownClass(cls):
        cls.callback_server.shutdown()
        cls.callback_server.server_close()
        for process in reversed(cls.processes):
            process.terminate()
            try:
                process.wait(timeout=5)
            except subprocess.TimeoutExpired:
                process.kill()

    def test_electroco_normal_payment_and_fault_modes(self):
        base = SERVICES["ElectroCo"][1]
        warmup_status, _ = request("GET", base + "/v1/bills/MTR-100045")
        self.assertEqual(warmup_status, 200, "ElectroCo inquiry warm-up failed")
        started = time.perf_counter()
        status, body = request("GET", base + "/v1/bills/MTR-100045")
        elapsed_ms = (time.perf_counter() - started) * 1000
        self.assertEqual(status, 200)
        self.assertLess(elapsed_ms, 100, f"Normal inquiry took {elapsed_ms:.1f} ms")

        status, _ = request("POST", base + "/_admin/fault", {"mode": "delay", "delaySeconds": 12, "operation": "payment"})
        self.assertEqual(status, 200)
        started = time.perf_counter()
        status, _ = request("GET", base + "/v1/bills/MTR-100045")
        self.assertEqual(status, 200)
        self.assertLess(time.perf_counter() - started, 2, "Payment-only delay affected inquiry")

        timeout_started = time.perf_counter()
        with self.assertRaises(TimeoutError, msg="A client timeout shorter than the 12-second delay should expire"):
            request("POST", base + "/v1/payments", {
                "paymentReference": "IT-HC2-TIMEOUT", "meterNumber": "MTR-100045",
                "billReference": "ECO-BILL-2026-0001", "amount": 250, "currency": "EGP"
            }, timeout=2)
        timeout_elapsed = time.perf_counter() - timeout_started
        self.assertGreaterEqual(timeout_elapsed, 1.5)
        self.assertLess(timeout_elapsed, 6, f"Client timeout took unexpectedly long: {timeout_elapsed:.2f} seconds")

        started = time.perf_counter()
        try:
            status, _ = request("POST", base + "/v1/payments", {
                "paymentReference": "IT-HC2-001", "meterNumber": "MTR-100045",
                "billReference": "ECO-BILL-2026-0001", "amount": 250, "currency": "EGP"
            }, timeout=16)
        except TimeoutError:
            self.fail("The payment request timed out before the configured 12-second delay completed")
        elapsed_seconds = time.perf_counter() - started
        self.assertEqual(status, 200)
        self.assertGreaterEqual(elapsed_seconds, 11.5, f"Injected payment delay was only {elapsed_seconds:.2f} seconds")

        status, _ = request("POST", base + "/_admin/fault", {"mode": "http500", "operation": "inquiry"})
        self.assertEqual(status, 200)
        status, _ = request("GET", base + "/v1/bills/MTR-100045")
        self.assertEqual(status, 500)
        status, _ = request("GET", base + "/v1/payments/UNKNOWN-REFERENCE")
        self.assertEqual(status, 404, "Inquiry-only outage affected payment status")
        request("POST", base + "/_admin/fault", {"mode": "none"})

    def test_electroco_v2_integer_piasters_hmac_and_fault_toggles(self):
        base = SERVICES["ElectroCo"][1]

        status, body = request("GET", base + "/v2/bills/MTR-100046")
        self.assertEqual(status, 200)
        bill = json.loads(body)
        self.assertEqual(bill["meterId"], "MTR-100046")
        self.assertEqual(bill["invoiceId"], "ECO-BILL-2026-0002")
        self.assertEqual(bill["amountPiasters"], 35000)
        self.assertEqual(bill["currencyCode"], "EGP")
        self.assertIn("paymentStatus", bill)
        self.assertNotIn("amount", bill)

        payload = {
            "clientPaymentId": "IT-ELECTROCO-V2-001",
            "meterId": "MTR-100046",
            "invoiceId": "ECO-BILL-2026-0002",
            "amountPiasters": 35000,
            "currencyCode": "EGP"
        }
        raw_body = json.dumps(payload, separators=(",", ":")).encode()
        signature = hmac.new(ELECTROCO_V2_SECRET.encode(), raw_body, hashlib.sha256).hexdigest()
        headers = {"Content-Type": "application/json", "X-ElectroCo-Signature": signature}

        status, body = request_raw("POST", base + "/v2/payments", raw_body, {
            "Content-Type": "application/json",
            "X-ElectroCo-Signature": "0" * 64
        })
        self.assertEqual(status, 401)
        self.assertEqual(json.loads(body)["errorCode"], "INVALID_SIGNATURE")

        status, body = request_raw("POST", base + "/v2/payments", raw_body, headers)
        self.assertEqual(status, 200)
        payment = json.loads(body)
        self.assertEqual(payment["clientPaymentId"], payload["clientPaymentId"])
        self.assertEqual(payment["amountPiasters"], 35000)
        self.assertEqual(payment["currencyCode"], "EGP")
        self.assertIn("providerPaymentId", payment)
        self.assertIn("paymentStatus", payment)
        self.assertNotIn("amount", payment)

        status, body = request("GET", base + "/v2/payments/IT-ELECTROCO-V2-001")
        self.assertEqual(status, 200)
        self.assertEqual(json.loads(body)["amountPiasters"], 35000)

        status, _ = request("POST", base + "/_admin/v2/fault", {
            "mode": "delay", "delaySeconds": 1, "operation": "inquiry"
        })
        self.assertEqual(status, 200)
        started = time.perf_counter()
        status, _ = request("GET", base + "/v2/bills/MTR-100045")
        self.assertEqual(status, 200)
        self.assertGreaterEqual(time.perf_counter() - started, 0.9)

        status, _ = request("POST", base + "/_admin/v2/fault", {
            "mode": "outage", "operation": "inquiry"
        })
        self.assertEqual(status, 200)
        status, body = request("GET", base + "/v2/bills/MTR-100045")
        self.assertEqual(status, 500)
        request("POST", base + "/_admin/v2/fault", {"mode": "none"})

    def test_aquaco_soap_fault_and_fast_mode_throughput(self):
        base = SERVICES["AquaCo"][1]
        envelope = """<?xml version="1.0"?>
        <soap:Envelope xmlns:soap="http://schemas.xmlsoap.org/soap/envelope/">
          <soap:Body><PayBill><PaymentReference>IT-AQUA-001</PaymentReference>
          <AccountNumber>AQUA-200045</AccountNumber><BillReference>AQUA-BILL-2026-0001</BillReference>
          <Amount>181.00</Amount><Currency>EGP</Currency></PayBill></soap:Body>
        </soap:Envelope>"""
        req = Request(base + "/", data=envelope.encode(), method="POST", headers={"Content-Type": "text/xml"})
        with urlopen(req, timeout=5) as response:
            xml = response.read().decode()
        self.assertIn("soap:Fault", xml)
        self.assertIn("AMOUNT_EXCEEDS_BILL", xml)

        status, _ = request("POST", base + "/_admin/fault", {"refusePayments": True})
        self.assertEqual(status, 200)
        refused_envelope = """<?xml version="1.0"?>
        <soap:Envelope xmlns:soap="http://schemas.xmlsoap.org/soap/envelope/">
          <soap:Body><PayBill><PaymentReference>IT-AQUA-REFUSED</PaymentReference>
          <AccountNumber>AQUA-200045</AccountNumber><BillReference>AQUA-BILL-2026-0001</BillReference>
          <Amount>180.00</Amount><Currency>EGP</Currency></PayBill></soap:Body>
        </soap:Envelope>"""
        refused_request = Request(base + "/", data=refused_envelope.encode(), method="POST", headers={"Content-Type": "text/xml"})
        with urlopen(refused_request, timeout=5) as response:
            refused_xml = response.read().decode()
        self.assertIn("soap:Fault", refused_xml)
        self.assertIn("BILLER_REFUSED", refused_xml)
        status, body = request("GET", base + "/_admin/fault")
        self.assertEqual(status, 200)
        self.assertTrue(json.loads(body)["refusePayments"])
        request("POST", base + "/_admin/fault", {"refusePayments": False})

        def inquiry(_):
            xml_body = '<soap:Envelope xmlns:soap="http://schemas.xmlsoap.org/soap/envelope/"><soap:Body><InquireBill><AccountNumber>AQUA-200045</AccountNumber></InquireBill></soap:Body></soap:Envelope>'
            req = Request(base + "/", data=xml_body.encode(), method="POST", headers={"Content-Type": "text/xml"})
            with urlopen(req, timeout=10) as response:
                return response.status

        started = time.perf_counter()
        with concurrent.futures.ThreadPoolExecutor(max_workers=100) as pool:
            statuses = list(pool.map(inquiry, range(200)))
        elapsed = time.perf_counter() - started
        self.assertTrue(all(status == 200 for status in statuses))
        throughput = len(statuses) / elapsed
        print(f"AquaCo fast-mode throughput: {throughput:.1f} requests/second")
        self.assertGreaterEqual(throughput, 100, f"AquaCo fast mode achieved only {throughput:.1f} requests/second")

    def test_topupnet_retries_and_duplicate_callback_signature(self):
        global callback_failures_remaining
        base = SERVICES["TopUpNet"][1]
        with callback_lock:
            callback_events.clear()
            callback_failures_remaining = 1
        callback_event.clear()
        status, _ = request("POST", base + "/topup", {
            "paymentReference": "IT-TOPUP-RETRY", "mobileNumber": "01000000000",
            "amount": 50, "currency": "EGP", "callbackUrl": "http://127.0.0.1:5199/callback"
        })
        self.assertEqual(status, 202)
        deadline = time.time() + 10
        while time.time() < deadline:
            with callback_lock:
                if len(callback_events) >= 2:
                    break
            time.sleep(0.1)
        with callback_lock:
            self.assertGreaterEqual(len(callback_events), 2)
            self.assertTrue(all(item[2] for item in callback_events))
        status, body = request("GET", base + "/topup/IT-TOPUP-RETRY")
        self.assertEqual(status, 200)
        self.assertEqual(json.loads(body)["status"], "success")

        with callback_lock:
            callback_events.clear()
            callback_failures_remaining = 0
        status, _ = request("POST", base + "/_admin/fault", {
            "duplicateSuccessCallbacks": True, "callbackOutcome": "success"
        })
        self.assertEqual(status, 200)
        status, _ = request("POST", base + "/topup", {
            "paymentReference": "IT-TOPUP-DUP", "mobileNumber": "01000000001",
            "amount": 60, "currency": "EGP", "callbackUrl": "http://127.0.0.1:5199/callback"
        })
        self.assertEqual(status, 202)
        deadline = time.time() + 10
        while time.time() < deadline:
            with callback_lock:
                if len(callback_events) >= 2:
                    break
            time.sleep(0.1)
        with callback_lock:
            self.assertEqual(len(callback_events), 2)
            self.assertTrue(all(item[2] for item in callback_events))
        request("POST", base + "/_admin/fault", {"duplicateSuccessCallbacks": False, "callbackOutcome": "success"})

    def test_smsgateway_accepts_notifications_module_contract(self):
        base = SERVICES["SmsGateway"][1]
        notification_id = "2a7c2d7e-73ac-4f30-8a65-25fbce2d7b20"
        account_id = "d7e14e3f-6b12-4db7-9d55-9dca52e90f44"
        status, response = request("POST", base + "/messages", {
            "notificationId": notification_id,
            "accountId": account_id,
            "paymentId": "2f9d6c1c-cc6b-4ad8-a9f7-b0bba2c39e12",
            "channel": "Sms",
            "subject": "Payment completed",
            "message": "Your payment was completed."
        })
        self.assertEqual(status, 202)
        message_id = json.loads(response)["messageId"]
        status, body = request("GET", base + "/_admin/messages/" + message_id)
        self.assertEqual(status, 200)
        recorded = json.loads(body)
        self.assertEqual(recorded["recipient"], account_id)
        self.assertEqual(recorded["channel"], "sms")
        self.assertEqual(recorded["correlationId"], notification_id)
        self.assertEqual(recorded["subject"], "Payment completed")

    def test_smsgateway_503_does_not_record_message(self):
        base = SERVICES["SmsGateway"][1]
        status, body = request("GET", base + "/_admin/messages")
        before = len(json.loads(body)["messages"])
        status, _ = request("POST", base + "/_admin/fault", {"unavailable": True})
        self.assertEqual(status, 200)
        status, _ = request("POST", base + "/messages", {
            "recipient": "+201000000000", "channel": "sms",
            "message": "Integration test", "correlationId": "IT-SMS-503"
        })
        self.assertEqual(status, 503)
        status, body = request("GET", base + "/_admin/messages")
        self.assertEqual(len(json.loads(body)["messages"]), before)
        request("POST", base + "/_admin/fault", {"unavailable": False})


if __name__ == "__main__":
    unittest.main(verbosity=2)
