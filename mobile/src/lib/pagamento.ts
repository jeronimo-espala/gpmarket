import type { Aluguel, FormaPagamento } from '../api/alugueis';
import { reais } from './formato.ts';

export const FORMAS: { valor: FormaPagamento; rotulo: string }[] = [
  { valor: 'pix', rotulo: 'Pix' },
  { valor: 'dinheiro', rotulo: 'Dinheiro' },
  { valor: 'cartao', rotulo: 'Cartão' },
];

export function nomeForma(f: FormaPagamento): string {
  return FORMAS.find((x) => x.valor === f)!.rotulo;
}

/** Como o dono fala: "no Pix", "em dinheiro", "no cartão". */
const COMO: Record<FormaPagamento, string> = { pix: 'no Pix', dinheiro: 'em dinheiro', cartao: 'no cartão' };

export function comoPagou(f: FormaPagamento): string {
  return COMO[f];
}

/** Primeiro bloco cobrado: Σ valor unitário × quantidade. */
export function valorPrimeiroBloco(linhas: { valor: number; quantidade: number }[]): number {
  return linhas.reduce((soma, l) => soma + l.valor * l.quantidade, 0);
}

export function aReceber(a: Pick<Aluguel, 'status' | 'pagoEm'>): boolean {
  return a.status !== 'cancelado' && a.pagoEm === null;
}

/** Linha de situação do pagamento. */
export function textoPagamento(
  a: Pick<Aluguel, 'status' | 'pagoEm' | 'formaPagamento' | 'valorTotal' | 'pagarNoFim'>,
): string {
  const valor = a.valorTotal === null ? '' : ` ${reais(a.valorTotal)}`;
  const como = a.formaPagamento ? ` ${COMO[a.formaPagamento]}` : '';
  if (a.pagoEm !== null) return `Pago${valor}${como}`;
  if (a.pagarNoFim && a.status === 'ativo') return 'Paga no fim';
  return `A receber${valor}${como}`;
}

export type Situacao = 'pago' | 'noFim' | 'aReceber';

/** Situação para o selo; null em cancelado. */
export function situacaoPagamento(a: Pick<Aluguel, 'status' | 'pagoEm' | 'pagarNoFim'>): Situacao | null {
  if (a.status === 'cancelado') return null;
  if (a.pagoEm !== null) return 'pago';
  if (a.pagarNoFim && a.status === 'ativo') return 'noFim';
  return 'aReceber';
}
