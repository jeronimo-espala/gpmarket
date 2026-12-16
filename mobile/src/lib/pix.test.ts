import { test } from 'node:test';
import assert from 'node:assert/strict';
import { pixCopiaECola } from './pix.ts';

// Os mesmos exemplos de backend/GpMarket.Api.Tests/PixCopiaEColaTests.cs: app e backend geram o mesmo texto.
test('pixCopiaECola com telefone', () =>
  assert.equal(
    pixCopiaECola({ chave: '+5521999990000', valor: 30, nome: 'Barraca do Zé', cidade: 'Rio de Janeiro', identificador: 'ABCDEFGHJK' }),
    '00020126360014br.gov.bcb.pix0114+5521999990000520400005303986540530.005802BR5913BARRACA DO ZE6014RIO DE JANEIRO62140510ABCDEFGHJK63046AE5',
  ));

test('pixCopiaECola corta nome e cidade e usa txid padrão', () =>
  assert.equal(
    pixCopiaECola({ chave: '52998224725', valor: 12.5, nome: 'Barraca Ação Praia Grande Muito Longa', cidade: 'São João de Meriti', identificador: '' }),
    '00020126330014br.gov.bcb.pix011152998224725520400005303986540512.505802BR5925BARRACA ACAO PRAIA GRANDE6015SAO JOAO DE MER62070503***63042BF9',
  ));
