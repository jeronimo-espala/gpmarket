import { test } from 'node:test';
import assert from 'node:assert/strict';
import { celularCompleto } from './celular.ts';

test('celularCompleto: com DDD', () => {
  assert.equal(celularCompleto('(21) 99999-0000'), true);
  assert.equal(celularCompleto('21 3333-4444'), true);
  assert.equal(celularCompleto('021 99999-0000'), true);
  assert.equal(celularCompleto('+351 912 345 678'), true);
});

test('celularCompleto: sem DDD ou curto demais', () => {
  assert.equal(celularCompleto('99999-0000'), false);
  assert.equal(celularCompleto('3333-4444'), false);
  assert.equal(celularCompleto(''), false);
  assert.equal(celularCompleto('+55'), false);
  assert.equal(celularCompleto('(21) 99999-00000'), false);
});
