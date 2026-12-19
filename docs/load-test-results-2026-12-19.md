# Load and outage test results — 2026-12-19

Executed against the local Docker Compose stack with the ElectroCo repeat-payment test switch enabled. The k6 load scenario was configured for 100 requests/second for 60 seconds with 500 maximum virtual users. Accounts were funded, admin-verified, and issued fresh JWTs. The first load invocation was rejected before making requests due to incorrect `open()` paths; the metrics below are from the subsequent correctly configured run.

## Payment load

| Metric | Result | Target | Outcome |
|---|---:|---:|---|
| Scheduled rate | 100 payments/s for 60s | 100 payments/s for 60s | Configured |
| Completed payments | 4,792 | At least 6,000 | Missed |
| Achieved completion rate | 77.41 payments/s | At least 100 payments/s | Missed |
| Dropped iterations | 1,209 | 0 | Missed |
| p95 HTTP duration | 7,910 ms | At most 250 ms | Missed |
| HTTP failures | 6 / 4,792 (0.13%) | Below 1% | Met |
| Payment acceptance checks | 4,786 passed, 6 failed | 100% | Missed |

The run hit the configured 500-VU ceiling. The API timing diagnostics showed multi-second p95 times in catalog validation (957 ms), fee calculation (1,793 ms), fraud assessment (2,108 ms), wallet hold placement (2,656 ms), and payment completion persistence (738 ms). These timings point to database/query contention in the current local stack; they are not isolated benchmark timings.

The saved k6 summary combines all non-2xx responses and does not preserve the six failures' status codes, so it cannot establish whether any were 5xx. The load script now records response counts by HTTP status for the next run.

Raw k6 output is in the ignored local artifact [`summary.json`](../artifacts/load-test/summary.json). It records the complete k6 metrics and threshold failures.

## ElectroCo outage isolation

All five assertions passed: ElectroCo's injected payment outage returned HTTP 500; AquaCo still returned the sample inquiry; TopUpNet accepted a new top-up; and the ElectroCo fault was reset. Raw k6 output is [`outage-summary.json`](../artifacts/load-test/outage-summary.json). Its 20% `http_req_failed` value is the expected injected ElectroCo 500; the outage check assertions all passed.

## Result

The load and outage scripts and evidence capture are implemented. The outage resilience check passed. The load test did not demonstrate the 100-TPS performance requirement on this stack, so NFR-2 remains unmet and SA-08 remains open pending performance work and a passing rerun.
