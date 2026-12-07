import http from 'k6/http';
import { check, sleep } from 'k6';
import { Counter, Trend } from 'k6/metrics';

const e2eDuration = new Trend('notification_e2e_ms', true);
const e2eSuccess = new Counter('notification_e2e_success');
const e2eFailure = new Counter('notification_e2e_failure');

const BASE_URL = __ENV.BASE_URL || 'http://localhost:8080';
const ACCESS_TOKEN = __ENV.ACCESS_TOKEN || '';
const CLIENT_ID = __ENV.CLIENT_ID || '';
const CLIENT_SECRET = __ENV.CLIENT_SECRET || '';
const KEYCLOAK_TOKEN_URL = __ENV.KEYCLOAK_TOKEN_URL || 'http://localhost:8180/realms/notification-system/protocol/openid-connect/token';
const READ_ACCESS_TOKEN = __ENV.READ_ACCESS_TOKEN || '';
const CHANNEL = __ENV.CHANNEL || 'InApp';
const VUS = Number(__ENV.VUS || 5);
const DURATION = __ENV.DURATION || '1m';
const RAMP_UP = __ENV.RAMP_UP || '15s';
const POLL_INTERVAL_MS = Number(__ENV.POLL_INTERVAL_MS || 500);
const TIMEOUT_MS = Number(__ENV.TIMEOUT_MS || (CHANNEL.toLowerCase() === 'email' ? 30000 : 5000));

export const options = {
  scenarios: {
    processing_e2e: {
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
    notification_e2e_ms: [CHANNEL.toLowerCase() === 'email' ? 'p(95)<30000' : 'p(95)<5000'],
    'http_req_failed{endpoint:create_notification_e2e}': ['rate<0.01'],
  },
};

export function setup() {
  const token = ACCESS_TOKEN || getClientCredentialsToken();
  if (!token) {
    throw new Error('Missing ACCESS_TOKEN or CLIENT_ID/CLIENT_SECRET.');
  }
  const readToken = READ_ACCESS_TOKEN || token;
  return { token, readToken };
}

export default function (data) {
  const idempotencyKey = `load-e2e-${__VU}-${__ITER}-${Date.now()}-${randomHex(8)}`;
  const createPayload = JSON.stringify({
    idempotencyKey,
    recipient: CHANNEL.toLowerCase() === 'email' ? `load-user-${__VU}@example.com` : `load-user-${__VU}`,
    channel: CHANNEL,
    content: `Load test e2e ${idempotencyKey}`,
    notificationTemplateId: null,
  });

  const startedAt = Date.now();
  const createResponse = http.post(`${BASE_URL}/api/notifications`, createPayload, {
    headers: {
      Authorization: `Bearer ${data.token}`,
      'Content-Type': 'application/json',
    },
    tags: { endpoint: 'create_notification_e2e' },
  });

  const created = check(createResponse, {
    'create status is 201 or 200': (r) => r.status === 201 || r.status === 200,
  });

  if (!created) {
    e2eFailure.add(1);
    sleep(1);
    return;
  }

  const createBody = createResponse.json() || {};
  const notificationId = createBody.notificationId || createBody.NotificationId || createBody.id || createBody.Id;
  if (!notificationId) {
    e2eFailure.add(1);
    sleep(1);
    return;
  }

  let sent = false;
  while (Date.now() - startedAt < TIMEOUT_MS) {
    const statusResponse = http.get(`${BASE_URL}/api/notifications/${notificationId}`, {
      headers: { Authorization: `Bearer ${data.readToken}` },
      tags: { endpoint: 'get_notification_status' },
    });

    if (statusResponse.status === 200) {
      const body = statusResponse.json() || {};
      const status = body.status || body.Status || body.notificationStatus || body.NotificationStatus;
      if (status === 'Sent') {
        sent = true;
        break;
      }
      if (status === 'Failed') {
        break;
      }
    }

    sleep(POLL_INTERVAL_MS / 1000);
  }

  const elapsed = Date.now() - startedAt;
  e2eDuration.add(elapsed);

  if (sent) {
    e2eSuccess.add(1);
  } else {
    e2eFailure.add(1);
  }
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

function randomHex(length) {
  let value = '';
  for (let i = 0; i < length; i += 1) {
    value += Math.floor(Math.random() * 16).toString(16);
  }
  return value;
}