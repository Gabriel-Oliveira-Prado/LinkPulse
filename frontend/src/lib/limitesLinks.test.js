import assert from 'node:assert/strict';
import test from 'node:test';
import { atingiuLimiteLinksVisitante } from './limitesLinks.js';

test('visitante pode criar até o terceiro link', () => {
  assert.equal(atingiuLimiteLinksVisitante(true, 2, 3), false);
  assert.equal(atingiuLimiteLinksVisitante(true, 3, 3), true);
});

test('conta não recebe o limite de links do visitante', () => {
  assert.equal(atingiuLimiteLinksVisitante(false, 3, null), false);
  assert.equal(atingiuLimiteLinksVisitante(false, 100, null), false);
});
