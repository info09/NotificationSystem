import http from 'k6/http';
import { check, sleep } from 'k6';
import { Counter, Trend } from 'k6/metrics';

const receiveDuration = new Trend('receive_integration_event_duration', true);
const receiveSuccess = new Counter('receive_integration_event_success');
const receiveFailure = new Counter('receive_integration_event_failure');

const BASE_URL = __ENV.BASE_URL || 'http://localhost:8080';
const ACCESS_TOKEN = __ENV.ACCESS_TOKEN || '';
const CLIENT_ID = __ENV.CLIENT_ID || '';
const CLIENT_SECRET = __ENV.CLIENT_SECRET || '';
const KEYCLOAK_TOKEN_URL = __ENV.KEYCLOAK_TOKEN_URL || 'http://localhost:8180/realms/notification-system/protocol/openid-connect/token';
const EVENT_TYPE = __ENV.EVENT_TYPE || 'OrderCreated';
const VUS = Number(__ENV.VUS || 10);
const DURATION = __ENV.DURATION || '1m';
const RAMP_UP = __ENV.RAMP_UP || '30s';

export const options = {
  scenarios: {
    receipt_integration_events: {
      executor: 'ramping-vus',
      startVUs: 1,
      stages: [
        { duration: RAMP_UP, target: VUS },
        { duration: DURATION, target: VUS },
        { duration: '15s', target: 0 },
      ],
      gracefulRampDown: '10s',
    },
  },
  thresholds: {
    'http_req_failed{endpoint:receive_integration_event}': ['rate<0.01'],
    'http_req_duration{endpoint:receive_integration_event}': ['p(95)<200', 'p(99)<500'],
  },
};

export function setup() {
  const token = ACCESS_TOKEN || getClientCredentialsToken();
  if (!token) {
    throw new Error('Missing ACCESS_TOKEN or CLIENT_ID/CLIENT_SECRET.');
  }
  return { token };
}

export default function (data) {
  const messageId = uuid();
  const eventId = uuid();
  const idempotencyKey = `load-ie-${__VU}-${__ITER}-${Date.now()}-${randomHex(8)}`;
  const payload = JSON.stringify({
    messageId,
    eventId,
    eventType: EVENT_TYPE,
    occurredAt: new Date().toISOString(),
    source: 'k6-load-test',
    idempotencyKey,
    version: '1.0',
    payload: {
      recipient: `load-user-${__VU}@example.com`,
      content: `Load test integration event ${idempotencyKey}`,
      orderId: `${__VU}-${__ITER}`,
    },
  });

  const response = http.post(`${BASE_URL}/api/integration-events`, payload, {
    headers: {
      Authorization: `Bearer ${data.token}`,
      'Content-Type': 'application/json',
    },
    tags: { endpoint: 'receive_integration_event' },
  });

  receiveDuration.add(response.timings.duration);
  const ok = check(response, {
    'receive integration event status is 201 or 200': (r) => r.status === 201 || r.status === 200,
  });

  if (ok) {
    receiveSuccess.add(1);
  } else {
    receiveFailure.add(1);
  }

  sleep(0.1);
}

function getClientCredentialsToken() {
  if (!CLIENT_ID || !CLIENT_SECRET) {
    return '';
  }

  // Lấy token trực tiếp từ Keycloak (OAuth2 client credentials) — endpoint token nội bộ đã gỡ ở ST-P14-08 (DEC-019).
  const response = http.post(
    KEYCLOAK_TOKEN_URL,
    { grant_type: 'client_credentials', client_id: CLIENT_ID, client_secret: CLIENT_SECRET },
    {
      headers: { 'Content-Type': 'application/x-www-form-urlencoded' },
      tags: { endpoint: 'client_credentials_token' },
    },
  );

  if (response.status !== 200) {
    throw new Error(`Failed to get client credentials token: ${response.status} ${response.body}`);
  }

  const body = response.json();
  return body.access_token || '';
}

function uuid() {
  return 'xxxxxxxx-xxxx-4xxx-yxxx-xxxxxxxxxxxx'.replace(/[xy]/g, (c) => {
    const r = Math.floor(Math.random() * 16);
    const v = c === 'x' ? r : (r & 0x3) | 0x8;
    return v.toString(16);
  });
}

function randomHex(length) {
  let value = '';
  for (let i = 0; i < length; i += 1) {
    value += Math.floor(Math.random() * 16).toString(16);
  }
  return value;
}