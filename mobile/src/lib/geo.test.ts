import { test } from 'node:test';
import assert from 'node:assert/strict';
import { altitudeParaZoom, centroEntre, distanciaMetros, metrosParaEnquadrar, mudouRumo, rumoValido, textoDistancia, zoomParaEnquadrar } from './geo.ts';

const praia = { latitude: -23.9935, longitude: -46.2565 };

test('distanciaMetros: mesmo ponto é zero', () => assert.equal(distanciaMetros(praia, praia), 0));

test('distanciaMetros: 0,001° de latitude ≈ 111 m', () => {
  const d = distanciaMetros(praia, { ...praia, latitude: praia.latitude + 0.001 });
  assert.ok(Math.abs(d - 111.2) < 0.5, String(d));
});

test('textoDistancia', () => {
  assert.equal(textoDistancia(0), 'Cliente bem perto');
  assert.equal(textoDistancia(14.9), 'Cliente bem perto');
  assert.equal(textoDistancia(15), 'Cliente a 15 m');
  assert.equal(textoDistancia(87), 'Cliente a 85 m');
  assert.equal(textoDistancia(88), 'Cliente a 90 m');
  assert.equal(textoDistancia(999), 'Cliente a 1,0 km'); // 999 arredonda para 1000 m: passa para km
  assert.equal(textoDistancia(1234), 'Cliente a 1,2 km');
});

test('centroEntre', () =>
  assert.deepEqual(centroEntre({ latitude: -24, longitude: -46 }, { latitude: -23, longitude: -45 }), {
    latitude: -23.5,
    longitude: -45.5,
  }));

test('zoomParaEnquadrar', () => {
  // margem de 2×: cada ponto fica a 50 dp da borda, e o pino (~40 dp acima da ponta) não corta
  assert.ok(Math.abs(zoomParaEnquadrar(100, -23, 200) - 17.14) < 0.01);
  assert.equal(zoomParaEnquadrar(5, -23, 200), 19);
  assert.equal(zoomParaEnquadrar(0, -23, 200), 19);
  // longe (amigo em outro bairro/cidade): afasta o quanto for preciso para caber os dois pinos
  assert.ok(Math.abs(zoomParaEnquadrar(20000, -23, 200) - 9.49) < 0.01);
  assert.equal(zoomParaEnquadrar(20_000_000, -23, 200), 2); // limite do Google Maps
});

test('metrosParaEnquadrar: o círculo da precisão cabe inteiro no mapa', () => {
  // sem precisão, ou círculo pequeno: enquadra só os dois pontos
  assert.equal(metrosParaEnquadrar(40, null), 40);
  assert.equal(metrosParaEnquadrar(40, 10), 40);
  // o cliente fica a metade da distância do centro e a borda a uma distância inteira:
  // o círculo cabe se o raio for até metade da distância
  assert.equal(metrosParaEnquadrar(40, 20), 40);
  assert.equal(metrosParaEnquadrar(10, 30), 60);
  assert.equal(metrosParaEnquadrar(0, 8), 16);
});

test('altitudeParaZoom: o mapa da Apple mostra a mesma área que o zoom do Google', () => {
  // zoom que mostra 200 m na altura de 200 dp (cliente a 100 m, margem 2×)
  const zoom = zoomParaEnquadrar(100, -23, 200);
  // câmera da Apple: campo de visão vertical de ~30°, então altitude = área / (2·tan 15°) ≈ 1,87 × 200 m
  assert.ok(Math.abs(altitudeParaZoom(zoom, -23, 200) - 373.2) < 0.5);
  // cliente a 11,8 km (o teste com o amigo): uns 44 km de altitude
  assert.ok(Math.abs(altitudeParaZoom(zoomParaEnquadrar(11800, -23, 200), -23, 200) - 44037) < 50);
});

test('rumoValido', () => {
  assert.equal(rumoValido(90, 85), 90);
  assert.equal(rumoValido(-1, 85), 85); // sem norte verdadeiro: usa o magnético
  assert.equal(rumoValido(-1, -1), null); // sem bússola
});

test('mudouRumo', () => {
  assert.equal(mudouRumo(null, 10), true);
  assert.equal(mudouRumo(10, 14), false);
  assert.equal(mudouRumo(10, 15), true);
  assert.equal(mudouRumo(359, 2), false); // cruza o norte: 3°
  assert.equal(mudouRumo(358, 5), true); // cruza o norte: 7°
});
