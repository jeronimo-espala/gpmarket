import { test } from 'node:test';
import assert from 'node:assert/strict';
import { reais } from './formato.ts';
import { modoDe, ROTULO_MODO, destinoDepoisDeCriar, mensagemPixWhatsApp } from './modoPraia.ts';

test('modoDe: só "tranquila" é tranquila', () => {
  assert.equal(modoDe('tranquila'), 'tranquila');
  assert.equal(modoDe('lotada'), 'lotada');
  assert.equal(modoDe('cheia'), 'lotada');
  assert.equal(modoDe(null), 'lotada');
  assert.equal(modoDe(undefined), 'lotada');
});

test('ROTULO_MODO', () => {
  assert.deepEqual(ROTULO_MODO, { lotada: 'Praia lotada', tranquila: 'Praia tranquila' });
});

test('destinoDepoisDeCriar: lotada', () => {
  assert.equal(destinoDepoisDeCriar('lotada', true, 'pix'), 'pix');
  assert.equal(destinoDepoisDeCriar('lotada', true, 'dinheiro'), 'voltar');
  assert.equal(destinoDepoisDeCriar('lotada', false, 'pix'), 'voltar');
});

test('destinoDepoisDeCriar: tranquila sempre mostra o QR da página', () => {
  assert.equal(destinoDepoisDeCriar('tranquila', true, 'pix'), 'qr');
  assert.equal(destinoDepoisDeCriar('tranquila', true, 'cartao'), 'qr');
  assert.equal(destinoDepoisDeCriar('tranquila', false, 'pix'), 'qr');
});

const base = { barracaNome: 'Barraca do Zé', valor: 25, chave: '(11) 91234-5678', codigo: '000201abc' };

test('mensagemPixWhatsApp: sem link', () => {
  const m = mensagemPixWhatsApp(base).split('\n');
  assert.equal(m[0], `Olá! Seu aluguel na Barraca do Zé ficou em ${reais(25)}.`);
  assert.deepEqual(m.slice(1), ['', 'Pix: (11) 91234-5678', '', 'Ou use o Pix copia e cola:', '000201abc']);
});

test('mensagemPixWhatsApp: com link', () => {
  const sem = mensagemPixWhatsApp(base);
  const com = mensagemPixWhatsApp({ ...base, link: 'https://x.y/c/1' });
  assert.equal(com, `${sem}\n\nAcompanhe seu aluguel: https://x.y/c/1`);
  assert.equal(mensagemPixWhatsApp({ ...base, link: null }), sem);
});
