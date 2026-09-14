import test from 'node:test';
import assert from 'node:assert/strict';
import { normalizarDominioPersonalizado, obterErroDominioPersonalizado } from './customDomains.js';

test('explica quando uma URL completa é usada como domínio personalizado', () => {
  const error = obterErroDominioPersonalizado('https://www.youtube.com/');

  assert.match(error, /campo principal/);
  assert.match(error, /domínio seu/);
});

test('aceita e normaliza um hostname sem protocolo ou caminho', () => {
  assert.equal(obterErroDominioPersonalizado('Go.Exemplo.com.'), null);
  assert.equal(normalizarDominioPersonalizado(' Go.Exemplo.com. '), 'go.exemplo.com');
});
