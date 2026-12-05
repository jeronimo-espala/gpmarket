import type { Modalidade } from '../api/itens';

/** "R$ 10" quando inteiro, "R$ 12,50" quando tem centavos: como numa placa de preços. */
export function reais(valor: number): string {
  const inteiro = Number.isInteger(valor);
  const [int, dec] = valor.toFixed(2).split('.');
  const milhar = int.replace(/\B(?=(\d{3})+(?!\d))/g, '.');
  return inteiro ? `R$ ${milhar}` : `R$ ${milhar},${dec}`;
}

/** Aceita "12", "12,5", "12.50", "1.200,00". Devolve null se não for número. */
export function lerValor(texto: string): number | null {
  const t = texto.trim();
  if (!t) return null;
  const normalizado = t.includes(',') ? t.replace(/\./g, '').replace(',', '.') : t;
  const n = Number(normalizado);
  return Number.isFinite(n) && n >= 0 ? Math.round(n * 100) / 100 : null;
}

/** Valor para preencher um campo de edição: "12,50" ou "10". */
export function valorParaCampo(valor: number): string {
  return Number.isInteger(valor) ? String(valor) : valor.toFixed(2).replace('.', ',');
}

export function nomeModalidade(m: Modalidade, duracaoHoras?: number | null): string {
  if (m === 'hora') return 'Hora';
  if (m === 'diaria') return 'Diária';
  // na placa, "4 horas" é como o cliente fala; "período" fica só na hora de cadastrar
  return duracaoHoras === 1 ? '1 hora' : `${duracaoHoras} horas`;
}
