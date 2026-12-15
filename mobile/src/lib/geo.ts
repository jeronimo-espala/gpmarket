// Contas do mapa até o cliente: distância, enquadramento e rumo da bússola.

export type Ponto = { latitude: number; longitude: number };

const RAIO_TERRA_M = 6371000;
const rad = (graus: number) => (graus * Math.PI) / 180;

/** Distância em linha reta (haversine), em metros. */
export function distanciaMetros(a: Ponto, b: Ponto): number {
  const dLat = rad(b.latitude - a.latitude);
  const dLon = rad(b.longitude - a.longitude);
  const h = Math.sin(dLat / 2) ** 2 + Math.cos(rad(a.latitude)) * Math.cos(rad(b.latitude)) * Math.sin(dLon / 2) ** 2;
  return 2 * RAIO_TERRA_M * Math.asin(Math.sqrt(h));
}

/** "Cliente a 85 m". Abaixo de 15 m o GPS não é preciso o bastante para dar número. */
export function textoDistancia(metros: number): string {
  if (metros < 15) return 'Cliente bem perto';
  const arredondado = Math.round(metros / 5) * 5; // de 5 em 5: o número não fica pulando
  if (arredondado >= 1000) return `Cliente a ${(arredondado / 1000).toFixed(1).replace('.', ',')} km`;
  return `Cliente a ${arredondado} m`;
}

export function centroEntre(a: Ponto, b: Ponto): Ponto {
  return { latitude: (a.latitude + b.latitude) / 2, longitude: (a.longitude + b.longitude) / 2 };
}

/**
 * Zoom do Google Maps para caber os dois pontos, centrados, num mapa de `alturaDp`.
 * Usa a altura (a menor dimensão) porque o mapa gira e a linha pode ficar em qualquer direção.
 */
export function zoomParaEnquadrar(metros: number, latitude: number, alturaDp: number): number {
  const metrosPorDp = (metros * 2) / alturaDp; // 2×: cada ponto a 1/4 da borda, sobra lugar para a cabeça do pino
  const zoom = Math.log2((156543.03392 * Math.cos(rad(latitude))) / metrosPorDp);
  return Math.min(19, Math.max(2, zoom)); // 19: mais perto não ajuda; 2: o mínimo do Google Maps
}

/**
 * Distância a usar no zoomParaEnquadrar para caber também o círculo da precisão do cliente.
 * O cliente fica a meia distância do centro e a borda a uma distância inteira:
 * o círculo cabe enquanto o raio for até metade da distância.
 */
export function metrosParaEnquadrar(distancia: number, precisao: number | null): number {
  return Math.max(distancia, 2 * (precisao ?? 0));
}

/** Acima disto a leitura veio do Wi-Fi ou da antena, não do GPS: a página do cliente nem envia. */
export const PRECISAO_ACEITAVEL_M = 50;

/**
 * O mapa da Apple (iPhone) ignora o zoom e usa a altitude da câmera, em metros.
 * Converte o zoom do Google na altitude que mostra a mesma área na altura do mapa,
 * com o campo de visão vertical de ~30° da câmera da Apple.
 */
export function altitudeParaZoom(zoom: number, latitude: number, alturaDp: number): number {
  const areaMetros = ((156543.03392 * Math.cos(rad(latitude))) / 2 ** zoom) * alturaDp;
  return areaMetros / (2 * Math.tan(rad(15)));
}

/** Rumo da bússola em graus; o expo-location devolve -1 quando não sabe. */
export function rumoValido(trueHeading: number, magHeading: number): number | null {
  if (trueHeading >= 0) return trueHeading;
  if (magHeading >= 0) return magHeading;
  return null;
}

/** Só gira o mapa a partir de `limiar` graus, para não tremer. Conta a volta pelo norte (359° → 2° é 3°). */
export function mudouRumo(anterior: number | null, novo: number, limiar = 5): boolean {
  if (anterior === null) return true;
  return Math.abs(((novo - anterior + 540) % 360) - 180) >= limiar;
}
