# Load and biller outage checks

The load test drives the authenticated PayLink payment endpoint and exports k6's JSON summary. The acceptance target is 100 started payments/second for 60 seconds, p95 PayLink response time at most 250 ms, and fewer than 1% HTTP failures. A successful run must have no dropped iterations and at least 6,000 iterations.

## 100 TPS run

Set `ELECTROCO_ALLOW_REPEAT_PAYMENTS=true` in `.env` for this test-only run. It lets the ElectroCo mock accept repeated payments to its sample meters; leave it `false` for normal development. Recreate the mock after changing the setting:

```sh
docker compose up -d --build
```

Provision, fund, and verify 1,500 load accounts and write fresh JWTs with:

```sh
python3 scripts/load/prepare-load-test.py --accounts 1500 --top-up 3500
```

The helper uses the development admin password from `.env` to verify the accounts, then logs in again so tokens contain the required Verified tier. It writes credentials to ignored local files under `scripts/load/tokens.json` and `artifacts/load-test/provisioning.json`. Set `PAYMENT_PAYLOAD_FILE` to a valid payment command for an enabled biller. The included `payment.example.json` targets the sample ElectroCo meter. The script creates a unique idempotency key for each iteration.

Run k6 in Docker:

```sh
mkdir -p artifacts/load-test
docker run --rm --network host --user "$(id -u):$(id -g)" -v "$PWD":/work -w /work grafana/k6 run \
  -e PAYLINK_TOKENS_FILE=./tokens.json \
  -e PAYMENT_PAYLOAD_FILE=./payment.example.json \
  --summary-export=artifacts/load-test/summary.json scripts/load/k6-payments.js
```

The script defaults to 100 iterations/second for 60 seconds. Override `RATE`, `DURATION`, `PRE_ALLOCATED_VUS`, or `MAX_VUS` with additional `-e NAME=value` options. The summary includes request rate and p95 latency; retain it with the run date and image revision as performance evidence. Thresholds fail if p95 exceeds 250 ms or HTTP failures reach 1%.

The latest run and its result are in [`load-test-results-2026-12-19.md`](load-test-results-2026-12-19.md). The run did not meet the throughput or latency targets, so NFR-2 remains open. `payment_response_status` records HTTP response counts by status in new summaries.

## ElectroCo outage isolation

This check injects HTTP 500 responses into ElectroCo's payment route, confirms the failure, then sends an AquaCo SOAP inquiry and a TopUpNet acceptance request while the fault is active. It resets the ElectroCo fault at the end. Run with all mock billers reachable from the host:

```sh
docker run --rm --network host --user "$(id -u):$(id -g)" -v "$PWD":/work -w /work grafana/k6 run scripts/load/k6-outage.js
```

This verifies the providers remain independently reachable during the ElectroCo fault. TopUpNet accepts asynchronously, so callback completion is not part of the availability assertion.
