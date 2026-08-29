import assert from 'node:assert/strict';
import test from 'node:test';
import { isSensitiveRequest } from './vite.config.js';

test('permite somente os módulos internos necessários ao Vite', () => {
  assert.equal(isSensitiveRequest('/node_modules/.vite/deps/react.js?v=abc123'), false);
  assert.equal(isSensitiveRequest('/node_modules/vite/dist/client/env.mjs'), false);
  assert.equal(isSensitiveRequest('/node_modules/other-package/index.js'), true);
});

test('continua bloqueando arquivos e diretórios sensíveis', () => {
  assert.equal(isSensitiveRequest('/.env.production'), true);
  assert.equal(isSensitiveRequest('/.git/config'), true);
  assert.equal(isSensitiveRequest('/api/%252e%252e%252f.env'), true);
  assert.equal(isSensitiveRequest('/secrets/private.key'), true);
});
