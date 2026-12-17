import { test } from 'node:test';
import assert from 'node:assert/strict';
import { FORMAS, aReceber, nomeForma, situacaoPagamento, textoPagamento, valorPrimeiroBloco } from './pagamento.ts';

const base = { status: 'ativo' as const, pagoEm: null, formaPagamento: null, valorTotal: null, pagarNoFim: false };

test('FORMAS na ordem do app', () => assert.deepEqual(FORMAS.map((f) => f.rotulo), ['Pix', 'Dinheiro', 'Cartão']));
test('nomeForma', () => assert.equal(nomeForma('cartao'), 'Cartão'));

test('valorPrimeiroBloco', () =>
  assert.equal(valorPrimeiroBloco([{ valor: 50, quantidade: 2 }, { valor: 15, quantidade: 1 }]), 115));

test('aReceber', () => {
  assert.equal(aReceber({ status: 'ativo', pagoEm: null }), true);
  assert.equal(aReceber({ status: 'finalizado', pagoEm: '2026-12-15T12:00:00Z' }), false);
  assert.equal(aReceber({ status: 'cancelado', pagoEm: null }), false);
});

test('textoPagamento: pago com forma', () =>
  assert.equal(
    textoPagamento({ ...base, pagoEm: '2026-12-15T12:00:00Z', formaPagamento: 'pix', valorTotal: 100 }),
    'Pago R$ 100 no Pix',
  ));
test('textoPagamento: pago em dinheiro e no cartão', () => {
  assert.equal(textoPagamento({ ...base, pagoEm: 'x', formaPagamento: 'dinheiro', valorTotal: 12.5 }), 'Pago R$ 12,50 em dinheiro');
  assert.equal(textoPagamento({ ...base, pagoEm: 'x', formaPagamento: 'cartao', valorTotal: 30 }), 'Pago R$ 30 no cartão');
});
test('textoPagamento: paga no fim', () => assert.equal(textoPagamento({ ...base, pagarNoFim: true }), 'Paga no fim'));
test('textoPagamento: a receber agora', () =>
  assert.equal(textoPagamento({ ...base, formaPagamento: 'pix', valorTotal: 100 }), 'A receber R$ 100 no Pix'));
test('textoPagamento: aluguel antigo, sem forma', () =>
  assert.equal(
    textoPagamento({ ...base, status: 'finalizado', pagoEm: '2026-12-15T12:00:00Z', valorTotal: 70, pagarNoFim: true }),
    'Pago R$ 70',
  ));
test('textoPagamento: finalizado e não pago vira a receber', () =>
  assert.equal(
    textoPagamento({ ...base, status: 'finalizado', pagarNoFim: true, formaPagamento: 'dinheiro', valorTotal: 70 }),
    'A receber R$ 70 em dinheiro',
  ));

test('situacaoPagamento', () => {
  assert.equal(situacaoPagamento({ status: 'ativo', pagoEm: '2026-12-15T12:00:00Z', pagarNoFim: false }), 'pago');
  assert.equal(situacaoPagamento({ status: 'ativo', pagoEm: null, pagarNoFim: true }), 'noFim');
  assert.equal(situacaoPagamento({ status: 'finalizado', pagoEm: null, pagarNoFim: true }), 'aReceber');
  assert.equal(situacaoPagamento({ status: 'ativo', pagoEm: null, pagarNoFim: false }), 'aReceber');
  assert.equal(situacaoPagamento({ status: 'cancelado', pagoEm: null, pagarNoFim: false }), null);
});
