import { test } from 'node:test';
import assert from 'node:assert/strict';
import { textoEstoqueHoje, textoLivres } from './estoque.ts';

test('sem reposição não mostra nada', () => assert.equal(textoEstoqueHoje(30, 0), null));
test('reposição no plural', () => assert.equal(textoEstoqueHoje(30, 10), 'Hoje: 40 (30 + 10 repostas)'));
test('reposição no singular', () => assert.equal(textoEstoqueHoje(30, 1), 'Hoje: 31 (30 + 1 reposta)'));
test('retirada no plural', () => assert.equal(textoEstoqueHoje(30, -2), 'Hoje: 28 (30 − 2 retiradas)'));
test('retirada no singular', () => assert.equal(textoEstoqueHoje(30, -1), 'Hoje: 29 (30 − 1 retirada)'));

test('livres usa o estoque do dia como total', () =>
  assert.equal(textoLivres({ quantidadeTotal: 30, reposicaoHoje: 10, quantidadeDisponivel: 35 }), '35 de 40 livres'));
test('livres com retirada', () =>
  assert.equal(textoLivres({ quantidadeTotal: 30, reposicaoHoje: -5, quantidadeDisponivel: 25 }), '25 de 25 livres'));
test('nenhum livre', () =>
  assert.equal(textoLivres({ quantidadeTotal: 30, reposicaoHoje: 0, quantidadeDisponivel: 0 }), 'nenhum livre'));
