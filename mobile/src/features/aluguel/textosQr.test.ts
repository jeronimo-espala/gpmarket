import { test } from 'node:test';
import assert from 'node:assert/strict';
import { textosQr } from './textosQr.ts';

test('textosQr ligada: explicação de hoje', () =>
  assert.equal(
    textosQr(true).explicacao,
    'Ele aponta a câmera do celular, abre o aluguel e envia a localização para você achar o guarda-sol.',
  ));

test('textosQr ligada: mensagem de hoje', () =>
  assert.equal(
    textosQr(true).mensagem('L'),
    'Oi! Aqui está o seu aluguel na praia 🏖️\nL\n\n' +
      '📍 Toque no link e envie sua localização, assim a gente te acha na areia.\n\n' +
      '👋 E quando for embora da praia, é só pedir pra encerrar na mesma página!',
  ));

test('textosQr desligada: explicação sem localização', () =>
  assert.equal(
    textosQr(false).explicacao,
    'Ele aponta a câmera do celular e abre o aluguel. Quando for embora, pode pedir pra encerrar por lá.',
  ));

test('textosQr desligada: mensagem só com link e encerramento', () => {
  const m = textosQr(false).mensagem('L');
  assert.ok(m.includes('L'));
  assert.ok(m.includes('pedir pra encerrar'));
  assert.ok(!m.includes('localização'));
  assert.ok(!m.includes('📍'));
});
