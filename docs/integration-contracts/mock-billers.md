# Mock Billers Integration Contract

**Status:** Proposed — pending review by the BillerIntegration owner  
**Branch:** `feature/mock-billers`  
**Scope:** ElectroCo, AquaCo, TopUpNet, and SmsGateway mock services

This document defines the external HTTP contracts exposed by the mock services. Provider-specific transport details stay inside the BillerIntegration adapters. The public `IBillerGateway` remains protocol-neutral.

## 1. Shared conventions

- All services use the ports listed below and are addressed by their Docker Compose service names from inside the Compose network.
- JSON endpoints use `Content-Type: application/json` and UTF-8.
- Monetary values in ElectroCo v1 and AquaCo are decimal amounts in the bill currency. ElectroCo v2 uses integer piasters.
- Timestamps are UTC ISO 8601 strings.
- Every payment request must carry a caller-generated unique payment reference. Repeating the same reference must not create a second payment.
- Admin fault endpoints are mock-only controls and must not be exposed as public production endpoints.
- Error responses must be deterministic and documented; adapters must not depend on free-form error text for business decisions.

## 2. ElectroCo REST API

**Base URL:** `http://electroco:5101`  
**Protocol:** REST / JSON  
**Initial implementation:** v1

### 2.1 Bill inquiry

`GET /v1/bills/{meterNumber}`

Successful response — `200 OK`:

```json
{
  "meterNumber": "MTR-100045",
  "customerName": "Sample Customer",
  "billReference": "ECO-BILL-2026-0001",
  "amount": 250.00,
  "currency": "EGP",
  "dueDate": "2026-12-25",
  "status": "unpaid"
}
```

Unknown meter — `404 Not Found`:

```json
{
  "code": "METER_NOT_FOUND",
  "message": "The meter number was not found."
}
```

### 2.2 Submit payment

`POST /v1/payments`

Request:

```json
{
  "paymentReference": "PL-20261216-000001",
  "meterNumber": "MTR-100045",
  "billReference": "ECO-BILL-2026-0001",
  "amount": 250.00,
  "currency": "EGP"
}
```

Successful response — `200 OK`:

```json
{
  "paymentReference": "PL-20261216-000001",
  "billerReference": "ECO-PAY-900001",
  "status": "completed",
  "message": "Payment completed."
}
```

A declined payment returns `422 Unprocessable Entity` with a stable error code, for example `BILL_ALREADY_PAID` or `AMOUNT_MISMATCH`. A repeated payment reference returns the original result and must not charge twice.

The normal payment response target is under 100 ms, excluding injected fault delay.

### 2.3 Payment status

`GET /v1/payments/{paymentReference}`

Response — `200 OK`:

```json
{
  "paymentReference": "PL-20261216-000001",
  "billerReference": "ECO-PAY-900001",
  "status": "completed"
}
```

Supported statuses: `completed`, `failed`, and `unknown`. Unknown references return `404 Not Found` with code `PAYMENT_NOT_FOUND`.

### 2.4 Daily settlement

`GET /v1/settlement/{date}`

The date path parameter uses `YYYY-MM-DD`.

Response — `200 OK`:

```json
{
  "date": "2026-12-16",
  "currency": "EGP",
  "paymentCount": 12,
  "totalAmount": 3000.00,
  "payments": [
    {
      "paymentReference": "PL-20261216-000001",
      "billerReference": "ECO-PAY-900001",
      "amount": 250.00,
      "status": "completed"
    }
  ]
}
```

### 2.5 Fault administration

`POST /_admin/fault`

Request to configure a delay:

```json
{
  "mode": "delay",
  "delaySeconds": 12
}
```

Request to simulate an outage:

```json
{
  "mode": "http500"
}
```

Disable fault injection:

```json
{
  "mode": "none"
}
```

The delay mode applies the configured delay (12 seconds for HC-2) to the selected operation. The optional `operation` field accepts `all`, `inquiry`, `payment`, or `status` and defaults to `all`. The HTTP 500 mode returns a server error for the selected operation. Admin response: `200 OK` with the active fault configuration, including its operation scope.

**HC-2 verification:** the integration test configures a 12-second payment delay and first sends a payment request with a 2-second client timeout. The test requires the client request to time out; it then sends a separate request with a 16-second timeout and requires a successful response after the injected delay. This verifies both the delayed provider behavior and the caller-side timeout boundary.

### 2.6 ElectroCo v2 — follow-up contract

`POST /v2/pay`

v2 is a separate compatibility contract and must not silently change v1. The request uses renamed fields and integer piasters:

```json
{
  "clientPaymentId": "PL-20261216-000001",
  "serviceAccount": "MTR-100045",
  "providerBillId": "ECO-BILL-2026-0001",
  "amountPiasters": 25000,
  "currencyCode": "EGP"
}
```

The response returns the client payment ID, provider transaction ID, and status using v2 field names. Exact response field names and the HMAC signing format are **pending agreement** with the BillerIntegration owner before implementation.

Proposed signing requirements:
- HMAC-SHA256 with a shared secret supplied through environment configuration.
- Signature sent in a dedicated request header.
- The exact canonical payload, encoding, header name, and comparison rules must be agreed and documented before coding.
- Secrets must never be committed to the repository or returned by admin endpoints.

## 3. AquaCo SOAP API

**Base URL:** `http://aquaco:5102`  
**Protocol:** SOAP 1.1 over HTTP with XML envelopes  
**Content type:** `text/xml; charset=utf-8`

The service exposes these SOAP operations:

- `InquireBill`: retrieve the bill for a water account.
- `PayBill`: submit a payment against a bill.
- `GetPaymentStatus`: retrieve the status of a submitted payment.

The SOAP action values, XML namespaces, and exact XSD element names must be fixed in the WSDL/XSD delivered with the mock service. The following is the proposed business shape, not a substitute for the final WSDL.

Proposed `InquireBill` body:

```xml
<InquireBill>
  <AccountNumber>AQUA-200045</AccountNumber>
</InquireBill>
```

Proposed successful inquiry result:

```xml
<InquireBillResponse>
  <BillReference>AQUA-BILL-2026-0001</BillReference>
  <CustomerName>Sample Customer</CustomerName>
  <Amount>180.00</Amount>
  <Currency>EGP</Currency>
  <Status>unpaid</Status>
</InquireBillResponse>
```

Proposed `PayBill` body:

```xml
<PayBill>
  <PaymentReference>PL-20261216-000002</PaymentReference>
  <AccountNumber>AQUA-200045</AccountNumber>
  <BillReference>AQUA-BILL-2026-0001</BillReference>
  <Amount>180.00</Amount>
  <Currency>EGP</Currency>
</PayBill>
```

A payment above the outstanding bill amount must be rejected with a SOAP Fault. Proposed stable fault codes:

- `AMOUNT_EXCEEDS_BILL`
- `BILL_NOT_FOUND`
- `BILL_ALREADY_PAID`

The normal simulated response latency is configurable between 2 and 4 seconds. A fast mode disables the artificial latency for load testing at 100 TPS. The selected latency mode must be configurable without rebuilding the image.

## 4. TopUpNet asynchronous REST API

**Base URL:** `http://topupnet:5103`  
**Protocol:** REST / JSON

### 4.1 Submit top-up

`POST /topup`

Request:

```json
{
  "paymentReference": "PL-20261216-000003",
  "mobileNumber": "01000000000",
  "amount": 100.00,
  "currency": "EGP",
  "callbackUrl": "http://backend:8080/api/webhooks/topupnet"
}
```

Accepted response — `202 Accepted`:

```json
{
  "paymentReference": "PL-20261216-000003",
  "status": "accepted"
}
```

Acceptance means the request was queued for processing; it does not mean the top-up completed.

### 4.2 Callback

TopUpNet sends a signed HTTP POST to the supplied callback URL after processing.

Success payload:

```json
{
  "paymentReference": "PL-20261216-000003",
  "providerReference": "TOP-700003",
  "status": "success",
  "processedAt": "2026-12-16T18:30:00Z"
}
```

Failure payload:

```json
{
  "paymentReference": "PL-20261216-000003",
  "providerReference": "TOP-700003",
  "status": "failed",
  "failureCode": "TOPUP_REJECTED",
  "processedAt": "2026-12-16T18:30:00Z"
}
```

The callback receiver must be idempotent. The mock must support a fault mode that sends the same success callback more than once to verify duplicate delivery handling.

The current mock signs the exact UTF-8 JSON request body with HMAC-SHA256 and sends the lowercase hexadecimal digest in `X-TopUpNet-Signature`, using `TOPUPNET_CALLBACK_SECRET`. This remains a provisional contract pending agreement with the BillerIntegration owner. Failed HTTP responses and transport errors are retried with bounded exponential backoff. `TOPUPNET_CALLBACK_MAX_ATTEMPTS` defaults to 3 (maximum 10), and `TOPUPNET_CALLBACK_RETRY_DELAY_MS` defaults to 250 ms. If all attempts fail, the mock leaves its payment status as `accepted` for later reconciliation. Duplicate-success mode sends the same callback twice, with an independent retry budget for each delivery.

## 5. SmsGateway REST API

**Base URL:** `http://smsgateway:5104`  
**Protocol:** REST / JSON

### 5.1 Submit a message

`POST /messages`

The gateway supports the generic mock request below for direct integration tests:

```json
{
  "recipient": "+201000000000",
  "channel": "sms",
  "message": "Your bill payment has been completed.",
  "correlationId": "PL-20261216-000001"
}
```

It also accepts the Notifications module provider contract sent by `HttpNotificationProvider`:

```json
{
  "notificationId": "2a7c2d7e-73ac-4f30-8a65-25fbce2d7b20",
  "accountId": "d7e14e3f-6b12-4db7-9d55-9dca52e90f44",
  "paymentId": "2f9d6c1c-cc6b-4ad8-a9f7-b0bba2c39e12",
  "channel": "Sms",
  "subject": "Payment completed",
  "message": "Your payment was completed."
}
```

For the Notifications module contract, the mock uses `accountId` as the recorded recipient and `notificationId` as the correlation ID. Channel names are normalized case-insensitively.

Successful response — `202 Accepted` (with an `X-Provider-Reference` response header):

```json
{
  "messageId": "SMS-800001",
  "status": "accepted"
}
```

Supported channels: `sms` and `push`.

### 5.2 Inspect recorded messages

`GET /_admin/messages`

Response — `200 OK`:

```json
{
  "messages": [
    {
      "messageId": "SMS-800001",
      "recipient": "+201000000000",
      "channel": "sms",
      "message": "Your bill payment has been completed.",
      "correlationId": "PL-20261216-000001",
      "status": "accepted",
      "createdAt": "2026-12-16T18:30:00Z"
    }
  ]
}
```

### 5.3 Fault administration

A mock-only admin control enables or disables service-unavailable mode. When enabled, message submission returns `503 Service Unavailable`. The exact admin route and request shape should be kept consistent with the other mock services and documented in the service README.

## 6. Mapping to the PayLink gateway contract

The provider adapters in BillerIntegration translate provider-specific requests and responses into the existing protocol-neutral contract:

- `InquireAsync` maps to ElectroCo `GET /v1/bills/{meterNumber}`, AquaCo `InquireBill`, or the relevant TopUpNet inquiry operation if one is added to its requirements.
- `PayAsync` maps to the provider payment operation. For TopUpNet, HTTP 202 maps to `BillerPaymentStatus.Accepted`, not `Completed`.
- `CheckStatusAsync` maps to each provider's status operation where available.
- Provider success maps to `Completed`; provider refusal maps to `Failed`; asynchronous acceptance maps to `Accepted`; ambiguous timeout or unavailable status maps to `Unknown`.

The current TopUpNet requirements specify top-up submission and callback but do not specify inquiry or status endpoints. Those operations must be clarified with the project owner before claiming full `IBillerGateway` support for TopUpNet.

SmsGateway is a notification transport and is not an implementation of `IBillerGateway`.

## 7. Docker Compose expectations

Add the four mock services to the existing Compose network with these container ports:

| Service | Container port |
|---|---:|
| ElectroCo | 5101 |
| AquaCo | 5102 |
| TopUpNet | 5103 |
| SmsGateway | 5104 |

The backend must use Compose service DNS names rather than `localhost` when calling the mock services. Publish host ports only when needed for local development or manual inspection. Configure URLs, secrets, latency modes, and fault defaults through environment variables. Do not hard-code secrets.

## 8. Owner decisions required before adapter contract sign-off

The mock services and their integration tests are implemented on `feature/mock-billers`. The following interface decisions remain open and require agreement between the mock-service owner and the BillerIntegration owner:

| Area | Decision required | Why it is still open |
|---|---|---|
| ElectroCo v1 | Confirm the JSON field names, required/optional fields, and stable error-code catalogue. | The mock currently exposes the documented v1 shape; the adapter owner must confirm it as the agreed provider-facing contract. |
| AquaCo | Provide/approve the WSDL or XSD, XML namespace, SOAPAction values, exact element names, and SOAP Fault structure. | The mock currently accepts SOAP 1.1 XML body operations, but the formal SOAP contract has not been agreed. |
| TopUpNet callback | Confirm callback URL ownership, HMAC canonicalization, signature header/encoding, retry policy, and duplicate-delivery expectations. | The mock currently signs the exact UTF-8 JSON body using HMAC-SHA256 and lowercase hex in `X-TopUpNet-Signature`; this is explicitly provisional. |
| TopUpNet capabilities | Confirm whether inquiry and payment-status endpoints are required in addition to top-up submission and callback. | The current requirements only define submission and callback, so full `IBillerGateway` coverage cannot yet be claimed. |
| SmsGateway | Confirm whether `202 Accepted` is the expected submission behavior and approve the mock-only admin fault route. | The mock accepts messages and records them in memory; the final notification-adapter expectations need owner confirmation. |

**Separate follow-up, not a blocker for the current v1 mock scope:** ElectroCo v2 response fields and its HMAC header/canonical payload must be agreed before v2 implementation. Root Docker Compose wiring is also a separate integration step and is not included in this branch's current mock-service change.

Until the decisions above are confirmed, treat this document as the implemented mock behavior plus a proposed integration contract—not as final approval of provider adapter compatibility.
