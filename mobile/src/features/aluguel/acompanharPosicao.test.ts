import { test } from 'node:test';
import assert from 'node:assert/strict';
import { acompanharPosicao, type ApiLocalizacao, type EstadoPosicao } from './acompanharPosicao.ts';

const esperar = () => new Promise((r) => setImmediate(r));
const praia = { latitude: -23.99, longitude: -46.25 };

/** API de localização falsa: o teste controla permissão, serviços, posição e bússola. */
function falsa(o: { permitido?: boolean; podePedir?: boolean; aceitaPedido?: boolean; servicos?: boolean } = {}) {
  const f = {
    permitido: o.permitido ?? true,
    servicos: o.servicos ?? true,
    pedidos: 0,
    posicao: null as ((p: { latitude: number; longitude: number }) => void) | null,
    rumo: null as ((h: { trueHeading: number; magHeading: number }) => void) | null,
    assinaturasRumo: 0,
    removidas: 0,
  };
  const assinatura = () => ({ remove: () => void f.removidas++ });
  const api: ApiLocalizacao = {
    permissao: async () => ({ granted: f.permitido, canAskAgain: o.podePedir ?? true }),
    pedirPermissao: async () => {
      f.pedidos++;
      f.permitido = o.aceitaPedido ?? false;
      return { granted: f.permitido };
    },
    servicosLigados: async () => f.servicos,
    observarPosicao: async (cb) => {
      f.posicao = cb;
      return assinatura();
    },
    observarRumo: async (cb) => {
      f.assinaturasRumo++;
      f.rumo = cb;
      return assinatura();
    },
  };
  return { f, api };
}

function iniciar(api: ApiLocalizacao) {
  const estados: EstadoPosicao[] = [];
  const parar = acompanharPosicao(api, (e) => estados.push(e), 5000);
  return { estados, ultimo: () => estados.at(-1), parar };
}

test('sem permissão: pede uma vez só e fica indisponível', async () => {
  const { f, api } = falsa({ permitido: false });
  const a = iniciar(api);
  await esperar();
  assert.equal(f.pedidos, 1);
  assert.deepEqual(a.ultimo(), { tipo: 'indisponivel' });
  a.parar();
});

test('permissão bloqueada (não pode pedir de novo): não abre o diálogo', async () => {
  const { f, api } = falsa({ permitido: false, podePedir: false });
  const a = iniciar(api);
  await esperar();
  assert.equal(f.pedidos, 0);
  assert.deepEqual(a.ultimo(), { tipo: 'indisponivel' });
  a.parar();
});

test('aceitou a permissão: começa buscando e fica ok com a posição', async () => {
  const { api, f } = falsa({ permitido: false, aceitaPedido: true });
  const a = iniciar(api);
  await esperar();
  assert.deepEqual(a.ultimo(), { tipo: 'buscando' });
  f.posicao!(praia);
  assert.deepEqual(a.ultimo(), { tipo: 'ok', posicao: praia, rumo: null });
  a.parar();
});

test('localização do celular desligada ao abrir: indisponível', async () => {
  const { api } = falsa({ servicos: false });
  const a = iniciar(api);
  await esperar();
  assert.deepEqual(a.ultimo(), { tipo: 'indisponivel' });
  a.parar();
});

test('desligar a localização no meio do uso cai para indisponível; religar volta com a próxima posição', async (t) => {
  t.mock.timers.enable({ apis: ['setInterval'] });
  const { api, f } = falsa();
  const a = iniciar(api);
  await esperar();
  f.posicao!(praia);
  assert.equal(a.ultimo()!.tipo, 'ok');

  f.servicos = false;
  t.mock.timers.tick(5000);
  await esperar();
  assert.deepEqual(a.ultimo(), { tipo: 'indisponivel' });

  f.servicos = true;
  f.posicao!(praia);
  assert.equal(a.ultimo()!.tipo, 'ok');
  a.parar();
});

test('rumo que chega antes da posição não se perde; só muda a partir de 5°', async () => {
  const { api, f } = falsa();
  const a = iniciar(api);
  await esperar();
  f.rumo!({ trueHeading: 90, magHeading: 70 });
  f.posicao!(praia);
  assert.deepEqual(a.ultimo(), { tipo: 'ok', posicao: praia, rumo: 90 });

  const antes = a.estados.length;
  f.rumo!({ trueHeading: 93, magHeading: 73 });
  assert.equal(a.estados.length, antes); // 3°: não avisa
  f.rumo!({ trueHeading: 96, magHeading: 76 });
  assert.deepEqual(a.ultimo(), { tipo: 'ok', posicao: praia, rumo: 96 });
  a.parar();
});

test('sem bússola (-1): rumo fica null', async () => {
  const { api, f } = falsa();
  const a = iniciar(api);
  await esperar();
  f.rumo!({ trueHeading: -1, magHeading: -1 });
  f.posicao!(praia);
  assert.deepEqual(a.ultimo(), { tipo: 'ok', posicao: praia, rumo: null });
  a.parar();
});

test('parar antes de tudo ligar: não liga a bússola e não avisa mais nada', async () => {
  const { api, f } = falsa();
  const a = iniciar(api);
  a.parar();
  await esperar();
  assert.equal(f.assinaturasRumo, 0);
  assert.equal(f.removidas, f.assinaturasRumo + (f.posicao ? 1 : 0)); // o que ligou já foi desligado
  const antes = a.estados.length;
  f.posicao?.(praia);
  assert.equal(a.estados.length, antes);
});

test('parar desliga posição, bússola e a conferência dos serviços', async (t) => {
  t.mock.timers.enable({ apis: ['setInterval'] });
  const { api, f } = falsa();
  const a = iniciar(api);
  await esperar();
  a.parar();
  assert.equal(f.removidas, 2);
  f.servicos = false;
  const antes = a.estados.length;
  t.mock.timers.tick(5000);
  await esperar();
  assert.equal(a.estados.length, antes);
});
