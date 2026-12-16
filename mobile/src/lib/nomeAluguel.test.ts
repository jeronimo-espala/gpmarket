import { test } from 'node:test';
import assert from 'node:assert/strict';
import { nomeDoAluguel } from './nomeAluguel.ts';

const itens = [{ quantidade: 2, nome: 'Cadeira' }];

test('nomeDoAluguel: número do dia', () =>
  assert.equal(nomeDoAluguel({ numeroDoDia: 7, clienteNome: null, itens }), 'Cliente #07'));
test('nomeDoAluguel: número e nome', () =>
  assert.equal(nomeDoAluguel({ numeroDoDia: 12, clienteNome: 'João', itens }), 'Cliente #12 · João'));
test('nomeDoAluguel: antigo com nome', () =>
  assert.equal(nomeDoAluguel({ numeroDoDia: null, clienteNome: 'João', itens }), 'João'));
test('nomeDoAluguel: antigo sem nome mostra os itens', () =>
  assert.equal(nomeDoAluguel({ numeroDoDia: null, clienteNome: null, itens }), '2 Cadeira'));
