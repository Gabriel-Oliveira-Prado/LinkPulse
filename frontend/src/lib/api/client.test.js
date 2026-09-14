import assert from 'node:assert/strict';
import test from 'node:test';
import { atualizarTokenCsrf, requisitarComTempoLimite, tratarResposta } from './client.js';
import { authApi } from './authApi.js';
import { linksApi } from './linksApi.js';

function mockFetch(t, responses) {
  const calls = [];
  t.mock.method(globalThis, 'fetch', async (url, options) => {
    calls.push({ url, ...options });
    assert.ok(responses.length, `Requisição inesperada: ${url}`);
    return responses.shift();
  });
  return calls;
}

test('listagem envia filtros escapados, cookies e sinal de cancelamento', async (t) => {
  const result = { itens: [], totalItens: 0, totalPaginas: 0 };
  const calls = mockFetch(t, [Response.json(result)]);
  const controller = new AbortController();
  assert.deepEqual(await linksApi.obterLinks(2, 10, { busca: 'a & b', status: 'all', pasta: '' }, {
    signal: controller.signal
  }), result);
  assert.equal(calls[0].url, '/api/v1/links?pagina=2&tamanhoPagina=10&busca=a+%26+b');
  assert.equal(calls[0].credentials, 'include');
  controller.abort();
  assert.equal(calls[0].signal.aborted, true);
});

test('login renova o CSRF e a próxima escrita usa o novo token', async (t) => {
  const calls = mockFetch(t, [
    Response.json({ token: 'visitante' }),
    new Response(null, { status: 204 }),
    Response.json({ token: 'conta' }),
    Response.json({ codigo: 'abc' })
  ]);
  await atualizarTokenCsrf();
  assert.deepEqual(await authApi.entrar('teste@example.com', 'senha'), {});
  await linksApi.criarLink({ urlOriginal: 'https://example.com' });

  assert.deepEqual(calls.map((call) => call.url), [
    '/api/v1/auth/csrf', '/api/v1/auth/login', '/api/v1/auth/csrf', '/api/v1/links'
  ]);
  assert.equal(calls[1].method, 'POST');
  assert.deepEqual(JSON.parse(calls[1].body), { email: 'teste@example.com', senha: 'senha' });
  assert.equal(calls[1].headers['X-CSRF-TOKEN'], 'visitante');
  assert.equal(calls[3].headers['X-CSRF-TOKEN'], 'conta');
  assert.equal(calls[3].headers['Content-Type'], 'application/json');
});

test('credenciais inválidas ficam no formulário; sessão expirada notifica a aplicação', async (t) => {
  const previousWindow = globalThis.window;
  globalThis.window = new EventTarget();
  t.after(() => { globalThis.window = previousWindow; });
  let unauthorized = 0;
  window.addEventListener('linkpulse:unauthorized', () => { unauthorized++; });
  const calls = mockFetch(t, [
    Response.json({ token: 'visitante' }),
    Response.json({ detail: 'Credenciais inválidas' }, { status: 401 }),
    new Response(null, { status: 401 })
  ]);
  await atualizarTokenCsrf();
  await assert.rejects(authApi.entrar('teste@example.com', 'incorreta'), { status: 401 });
  assert.equal(unauthorized, 0);
  assert.equal(calls.length, 2);
  await assert.rejects(authApi.obterSessao(), { status: 401 });
  assert.equal(unauthorized, 1);
});

test('validação mostra o erro do campo e preserva os dados de domínio', async () => {
  await assert.rejects(tratarResposta(Response.json({
    title: 'One or more validation errors occurred.',
    errors: { UrlOriginal: ['Informe uma URL válida.'] }
  }, { status: 400 })), { message: 'Informe uma URL válida.', status: 400 });

  await assert.rejects(tratarResposta(Response.json({
    detail: 'Limite atingido', codigo: 'limite_links_visitante', limite: 3
  }, { status: 409 })), { message: 'Limite atingido', status: 409, codigo: 'limite_links_visitante', limite: 3 });
});

test('respostas não JSON mantêm uma mensagem de erro HTTP', async () => {
  await assert.rejects(tratarResposta(new Response('indisponível', { status: 503 })), {
    message: 'Erro HTTP 503', status: 503
  });
});

function mockPendingFetch(t) {
  t.mock.method(globalThis, 'fetch', (_url, { signal }) => new Promise((_resolve, reject) => {
    signal.addEventListener('abort', () => reject(signal.reason), { once: true });
  }));
}

test('cancelamento da tela preserva AbortError', async (t) => {
  mockPendingFetch(t);
  const controller = new AbortController();
  const request = requisitarComTempoLimite('/teste', { signal: controller.signal });
  controller.abort();
  await assert.rejects(request, { name: 'AbortError' });
});

test('timeout continua sendo informado como erro de tempo limite', async (t) => {
  t.mock.timers.enable({ apis: ['setTimeout'] });
  mockPendingFetch(t);
  const request = requisitarComTempoLimite('/teste', {}, 100);
  t.mock.timers.tick(100);
  await assert.rejects(request, /tempo limite/);
});

test('operações sem corpo enviam CSRF e a exportação continua retornando Blob', async (t) => {
  const calls = mockFetch(t, [
    Response.json({ token: 'token' }), new Response(null, { status: 204 }),
    new Response('codigo,url\nabc,https://example.com', { headers: { 'Content-Type': 'text/csv' } })
  ]);
  await atualizarTokenCsrf();
  await linksApi.excluirLink('codigo/a');
  assert.equal(calls[1].url, '/api/v1/links/codigo%2Fa');
  assert.equal(calls[1].method, 'DELETE');
  assert.equal(calls[1].headers['X-CSRF-TOKEN'], 'token');
  assert.equal(calls[1].body, undefined);
  const csv = await linksApi.baixarLinksCsv();
  assert.equal(csv.type, 'text/csv');
  assert.match(await csv.text(), /abc,https:\/\/example.com/);
});
