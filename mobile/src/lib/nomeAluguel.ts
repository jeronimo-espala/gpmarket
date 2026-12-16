import type { Aluguel } from '../api/alugueis';

type ItemResumo = { quantidade: number; nome: string };

/** "2 Guarda-sol, 4 Cadeira de praia". */
export const resumoItens = (a: { itens: ItemResumo[] }) => a.itens.map((i) => `${i.quantidade} ${i.nome}`).join(', ');

/**
 * Como chamar o aluguel nas listas: "Cliente #07" (número do dia), com o nome se o dono anotou.
 * Aluguéis antigos, sem número: o nome, ou o que o cliente levou.
 */
export function nomeDoAluguel(a: Pick<Aluguel, 'clienteNome' | 'numeroDoDia'> & { itens: ItemResumo[] }): string {
  if (a.numeroDoDia == null) return a.clienteNome ?? resumoItens(a);
  const numero = `Cliente #${String(a.numeroDoDia).padStart(2, '0')}`;
  return a.clienteNome ? `${numero} · ${a.clienteNome}` : numero;
}
