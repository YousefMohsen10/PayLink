import http from 'k6/http';
import { check } from 'k6';
import { Counter } from 'k6/metrics';
import exec from 'k6/execution';

const baseUrl = (__ENV.PAYLINK_URL || 'http://localhost:5080').replace(/\/$/, '');
// k6 resolves relative open() paths from the script directory (scripts/load/).
const tokens = JSON.parse(open(__ENV.PAYLINK_TOKENS_FILE || './tokens.json'));
const body = JSON.parse(open(__ENV.PAYMENT_PAYLOAD_FILE || './payment.example.json'));
const failures = new Counter('payment_failures');
const responseStatuses = new Counter('payment_response_status');

if (!Array.isArray(tokens) || tokens.length === 0) {
  throw new Error('PAYLINK_TOKENS_FILE must contain a non-empty JSON array of access tokens.');
}

const rate = Number(__ENV.RATE || 100);
const duration = __ENV.DURATION || '60s';

function durationSeconds(value) {
  const match = /^(\d+)(s|m)$/.exec(value.trim());
  if (!match) {
    throw new Error(`Unsupported DURATION '${value}'. Use a value such as 60s or 2m.`);
  }
  return Number(match[1]) * (match[2] === 'm' ? 60 : 1);
}

const expectedIterations = Math.floor(rate * durationSeconds(duration));
// Default fraud controls allow 5 payment attempts per account in a rolling 60s window.
const minimumAccounts = Math.ceil(expectedIterations / 5);
if (tokens.length < minimumAccounts) {
  console.warn(
    `Only ${tokens.length} tokens supplied; a ${rate} TPS run for ${duration} needs at least ` +
      `${minimumAccounts} accounts to stay inside the 5-attempts/60s fraud velocity limit.`,
  );
}

export const options = {
  scenarios: {
    payments: {
      executor: 'constant-arrival-rate',
      rate,
      timeUnit: '1s',
      duration,
      preAllocatedVUs: Number(__ENV.PRE_ALLOCATED_VUS || 120),
      maxVUs: Number(__ENV.MAX_VUS || 500),
    },
  },
  thresholds: {
    http_req_failed: ['rate<0.01'],
    http_req_duration: ['p(95)<250'],
    payment_failures: ['count==0'],
    dropped_iterations: ['count==0'],
    iterations: [`count>=${expectedIterations}`],
  },
  summaryTrendStats: ['avg', 'min', 'med', 'max', 'p(90)', 'p(95)', 'p(99)'],
};

export default function () {
  // Rotate accounts globally across all VUs so each account stays inside its velocity budget.
  const token = tokens[exec.scenario.iterationInTest % tokens.length];
  const response = http.post(`${baseUrl}/api/payments/`, JSON.stringify(body), {
    headers: {
      Authorization: `Bearer ${token}`,
      'Content-Type': 'application/json',
      'Idempotency-Key': `load-${exec.scenario.iterationInTest}-${Date.now()}`,
    },
    timeout: '30s',
  });
  responseStatuses.add(1, { status: String(response.status) });
  const ok = check(response, { 'payment accepted': (r) => r.status === 200 || r.status === 202 });
  if (!ok) failures.add(1);
}
