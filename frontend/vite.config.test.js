import assert from 'node:assert/strict';
import test from 'node:test';
import { spawnSync } from 'node:child_process';
import { request } from 'node:http';
import { fileURLToPath } from 'node:url';
import { createServer } from 'vite';
import { isSensitiveRequest, securityHeaders } from './vite.config.js';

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
  assert.equal(isSensitiveRequest('/package.json'), true);
  assert.equal(isSensitiveRequest('/vite.config.js'), true);
});

test('CSP publicada bloqueia scripts inline e mantém estilos usados pela interface', () => {
  const headers = securityHeaders();
  assert.match(headers['Content-Security-Policy'], /script-src 'self';/);
  assert.match(headers['Content-Security-Policy'], /script-src-attr 'none'/);
  assert.doesNotMatch(headers['Content-Security-Policy'], /unsafe-eval|ws:\/\//);
  assert.match(headers['Content-Security-Policy'], /style-src 'self' 'unsafe-inline'/);
  assert.match(headers['Permissions-Policy'], /camera=\(\)/);
});

const projectDirectory = fileURLToPath(new URL('.', import.meta.url));
const viteCli = fileURLToPath(new URL('./node_modules/vite/bin/vite.js', import.meta.url));

for (const [label, args, expected] of [
  ['dev em interface pública', ['--host', '0.0.0.0'], /somente em localhost/],
  ['preview em interface pública', ['preview', '--host', '0.0.0.0'], /somente em localhost/],
  ['dev em modo produção', ['--mode', 'production'], /Publique o dist/],
  ['build com source maps', ['build', '--sourcemap'], /Source maps não podem/]
]) {
  test(`recusa ${label}`, () => {
    const result = spawnSync(process.execPath, [viteCli, ...args], {
      cwd: projectDirectory,
      env: { ...process.env, NODE_ENV: 'development', ASPNETCORE_ENVIRONMENT: 'Development', DOTNET_ENVIRONMENT: 'Development' },
      encoding: 'utf8',
      timeout: 15000
    });
    assert.ifError(result.error);
    assert.notEqual(result.status, 0);
    assert.match(result.stderr + result.stdout, expected);
  });
}

test('servidor local entrega a página com headers e bloqueia metadados e Host externo', async (t) => {
  const server = await createServer({
    configFile: fileURLToPath(new URL('./vite.config.js', import.meta.url)),
    server: { port: 0, hmr: false, watch: null }
  });
  t.after(() => server.close());
  await server.listen();
  const port = server.httpServer.address().port;

  const get = (path, host = 'localhost') => new Promise((resolve, reject) => {
    const req = request({ hostname: '127.0.0.1', port, path, headers: { Host: host } }, response => {
      response.resume();
      response.on('end', () => resolve({ status: response.statusCode, headers: response.headers }));
    });
    req.on('error', reject);
    req.end();
  });

  const page = await get('/');
  assert.equal(page.status, 200);
  assert.match(page.headers['content-security-policy'], /frame-ancestors 'none'/);
  assert.equal(page.headers['x-content-type-options'], 'nosniff');
  assert.equal((await get('/src/main.jsx')).status, 200);
  for (const path of ['/.env', '/.git/config', '/package.json', '/vite.config.js']) {
    assert.equal((await get(path)).status, 404, path);
  }
  assert.equal((await get('/', 'evil.example')).status, 403);
});
