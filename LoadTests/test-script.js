import http from 'k6/http';
import { check, sleep } from 'k6';

// Use localhost for testing
const BASE_URL = __ENV.APP_URL || 'http://localhost:5000';

export const options = {
    stages: [
        { duration: '1m', target: 50 },   // Ramp up to 50 users
        { duration: '3m', target: 50 },   // Stay at 50 users
        { duration: '1m', target: 0 },    // Ramp down to 0
    ],
    thresholds: {
        http_req_duration: ['p(95)<2000'], // 95% under 2 seconds
        http_req_failed: ['rate<0.1'],     // Less than 10% errors
    },
};

export default function () {
    // Test Home Page
    let response = http.get(`${BASE_URL}/`);
    check(response, {
        'home page status is 200': (r) => r.status === 200,
        'home page loaded': (r) => r.body && r.body.length > 0,
    });

    // Test Donations Page
    response = http.get(`${BASE_URL}/Donation`);
    check(response, {
        'donations page status is 200': (r) => r.status === 200,
    });

    // Test Registration Page
    response = http.get(`${BASE_URL}/Auth/Register`);
    check(response, {
        'register page status is 200': (r) => r.status === 200,
    });

    // Simulate user think time
    sleep(Math.random() * 2 + 1); // 1-3 seconds
}