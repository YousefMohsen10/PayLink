import http from 'k6/http';
import { check, fail } from 'k6';

const electroCo = __ENV.ELECTROCO_URL || 'http://localhost:5101';
const aquaCo = __ENV.AQUACO_URL || 'http://localhost:5102';
const topUpNet = __ENV.TOPUPNET_URL || 'http://localhost:5103';
const callbackUrl = __ENV.TOPUPNET_CALLBACK_URL || 'http://localhost:5080/api/callbacks/topupnet';

export const options = { vus: 1, iterations: 1, thresholds: { checks: ['rate==1'] } };

export default function () {
  const fault = http.post(`${electroCo}/_admin/fault`, JSON.stringify({ mode: 'http500', operation: 'payment' }), {
    headers: { 'Content-Type': 'application/json' },
  });
  if (!check(fault, { 'ElectroCo outage injected': (r) => r.status === 200 })) fail('Could not inject ElectroCo outage');

  const electroPayment = http.post(`${electroCo}/v1/payments`, JSON.stringify({
    paymentReference: `outage-electro-${Date.now()}`, meterNumber: 'MTR-100045',
    billReference: 'ECO-BILL-2026-0001', amount: 250, currency: 'EGP',
  }), { headers: { 'Content-Type': 'application/json' } });
  check(electroPayment, { 'ElectroCo returns injected outage': (r) => r.status === 500 });

  const aquaSoap = '<?xml version="1.0"?><soap:Envelope xmlns:soap="http://schemas.xmlsoap.org/soap/envelope/"><soap:Body><InquireBill><AccountNumber>AQUA-200045</AccountNumber></InquireBill></soap:Body></soap:Envelope>';
  const aquaResponse = http.post(aquaCo, aquaSoap, { headers: { 'Content-Type': 'text/xml' } });
  check(aquaResponse, { 'AquaCo inquiry remains available': (r) => r.status === 200 && r.body.includes('AQUA-BILL-2026-0001') });

  const topUpResponse = http.post(`${topUpNet}/topup`, JSON.stringify({
    paymentReference: `outage-topup-${Date.now()}`, mobileNumber: '01000000000',
    amount: 10, currency: 'EGP', callbackUrl,
  }), { headers: { 'Content-Type': 'application/json' } });
  check(topUpResponse, { 'TopUpNet accepts top-up during ElectroCo outage': (r) => r.status === 202 });

  const reset = http.post(`${electroCo}/_admin/fault`, JSON.stringify({ mode: 'none' }), {
    headers: { 'Content-Type': 'application/json' },
  });
  check(reset, { 'ElectroCo fault reset': (r) => r.status === 200 });
}
