import { test } from 'node:test';
import assert from 'node:assert/strict';
import { textoEstoqueHoje } from './estoque.ts';

test('sem reposição não mostra nada', () => assert.equal(textoEstoqueHoje(30, 0), null));
test('reposição no plural', () => assert.equal(textoEstoqueHoje(30, 10), 'Hoje: 40 (30 + 10 repostas)'));
test('reposição no singular', () => assert.equal(textoEstoqueHoje(30, 1), 'Hoje: 31 (30 + 1 reposta)'));
test('retirada no plural', () => assert.equal(textoEstoqueHoje(30, -2), 'Hoje: 28 (30 − 2 retiradas)'));
test('retirada no singular', () => assert.equal(textoEstoqueHoje(30, -1), 'Hoje: 29 (30 − 1 retirada)'));
