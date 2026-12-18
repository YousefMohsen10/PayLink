# Mock Biller Services

This directory contains independent .NET 10 mock services for the PayLink integration layer.

## Services

| Service | Port | Protocol |
|---|---:|---|
| ElectroCo | 5101 | REST / JSON |
| AquaCo | 5102 | SOAP 1.1 / XML |
| TopUpNet | 5103 | REST / JSON with asynchronous callback |
| SmsGateway | 5104 | REST / JSON |

Each service exposes `GET /health`. The mock services use in-memory sample data and reset their state when their containers restart. They are intended for local development and integration testing only.

## ElectroCo

Sample meter: `MTR-100045`.

- `GET /v1/bills/{meterNumber}`
- `POST /v1/payments`
- `GET /v1/payments/{paymentReference}`
- `GET /v1/settlement/{yyyy-MM-dd}`
- `POST /_admin/fault` with `{"mode":"none"}`, `{"mode":"delay","delaySeconds":12,"operation":"payment"}`, or `{"mode":"http500","operation":"all"}`. Supported operations are `all`, `inquiry`, `payment`, and `status`; omitting `operation` keeps the default `all` scope.

Payment references are idempotent. Repeated requests return the original result.

### ElectroCo v2 (provisional mock contract)

The v2 routes are additive; the v1 routes and payloads remain unchanged.

- `GET /v2/bills/{meterId}` returns renamed fields: `meterId`, `invoiceId`, `amountPiasters`, `currencyCode`, and `paymentStatus`.
- `POST /v2/payments` accepts `clientPaymentId`, `meterId`, `invoiceId`, `amountPiasters` (positive integer), and `currencyCode`.
- `GET /v2/payments/{clientPaymentId}` returns `clientPaymentId`, `providerPaymentId`, `paymentStatus`, and `amountPiasters`.
- Payment requests must include `X-ElectroCo-Signature`, a lowercase hexadecimal HMAC-SHA256 of the exact raw UTF-8 request body, using `ELECTROCO_V2_HMAC_SECRET`. The comparison is constant-time. Missing or invalid signatures return HTTP 401; a missing server secret returns HTTP 503.
- `POST /_admin/v2/fault` accepts `none`, `delay`, or `outage`, optionally scoped to `inquiry`, `payment`, or `status`. Delay values must be between 1 and 60 seconds.

Example payment body:

```json
{
  "clientPaymentId": "PAY-CLIENT-001",
  "meterId": "MTR-100046",
  "invoiceId": "ECO-BILL-2026-0002",
  "amountPiasters": 35000,
  "currencyCode": "EGP"
}
```

This field naming and signing convention is an implementation proposal for the mock contract, not a claim of provider approval. Confirm it with the BillerIntegration owner before treating it as the external ElectroCo contract.

## AquaCo

Sample account: `AQUA-200045`.

Send SOAP 1.1 envelopes to `POST /`. Supported body operations are `InquireBill`, `PayBill`, and `GetPaymentStatus`. SOAP Fault details include stable error codes such as `AMOUNT_EXCEEDS_BILL`, `BILL_NOT_FOUND`, and `BILL_ALREADY_PAID`.

- `POST /_admin/fault` with `{"refusePayments":true}` makes payment requests return a SOAP Fault with `BILLER_REFUSED`; set it to false to restore normal payment processing. `GET /_admin/fault` reports the current setting.

Configure latency with `AQUACO_LATENCY_SECONDS` (default: 3). Set `AQUACO_FAST_MODE=true` to disable artificial latency for load testing.

## TopUpNet

- `POST /topup` returns `202 Accepted`.
- `GET /topup/{paymentReference}` reports the mock's latest delivery status.
- `POST /_admin/fault` with `{"duplicateSuccessCallbacks":true,"callbackOutcome":"success"}` enables duplicate success delivery. Set `callbackOutcome` to `failed` to simulate a failed top-up callback.

The callback payload is signed with HMAC-SHA256 and sent in `X-TopUpNet-Signature`. The provisional canonical payload is the exact UTF-8 JSON body sent over HTTP. Configure the shared secret with `TOPUPNET_CALLBACK_SECRET` and the callback delay with `TOPUPNET_PROCESSING_DELAY_SECONDS` (default: 5). Failed HTTP responses and transport errors are retried with bounded exponential backoff. Configure retries with `TOPUPNET_CALLBACK_MAX_ATTEMPTS` (default: 3, maximum: 10) and `TOPUPNET_CALLBACK_RETRY_DELAY_MS` (default: 250). A payment remains `accepted` if callback delivery exhausts its retries, so the caller can reconcile it later. Duplicate-success mode sends the same callback payload twice; each delivery has its own retry budget. The signature header and canonicalization are provisional until confirmed with the BillerIntegration owner.

## SmsGateway

- `POST /messages` accepts `sms` and `push` channels.
- `GET /_admin/messages` lists recorded messages.
- `POST /_admin/fault` with `{"unavailable":true}` makes submissions return HTTP 503. Set it to false to restore normal operation.

## Local development

Build each service from its own directory with Docker:

```sh
docker build -t paylink-electroco ./mock-billers/ElectroCo
docker build -t paylink-aquaco ./mock-billers/AquaCo
docker build -t paylink-topupnet ./mock-billers/TopUpNet
docker build -t paylink-smsgateway ./mock-billers/SmsGateway
```

All four services are wired into the root Docker Compose stack. Start them with `docker compose up --build`; the root README documents the full local environment.

## Integration tests

The integration test suite starts all four services locally, exercises ElectroCo v2 integer-piaster payloads, valid/invalid HMAC signatures and v2 delay/outage controls, as well as fault injection (including the ElectroCo HC-2 client timeout against a 12-second injected delay), validates TopUpNet callback signatures and retries, checks that SMS failures are not recorded, and asserts AquaCo fast-mode throughput of at least 100 requests per second.

Requirements: .NET 10 SDK and Python 3.12 or later.

Run from the repository root:

```sh
dotnet build mock-billers/ElectroCo/ElectroCo.csproj --configuration Release
dotnet build mock-billers/AquaCo/AquaCo.csproj --configuration Release
dotnet build mock-billers/TopUpNet/TopUpNet.csproj --configuration Release
dotnet build mock-billers/SmsGateway/SmsGateway.csproj --configuration Release
python mock-billers/tests/integration_tests.py
```

The test runner starts and stops the service processes automatically. It uses local ports 5101-5104 and callback port 5199; make sure those ports are available.
