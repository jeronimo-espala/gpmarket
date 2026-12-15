/**
 * Texto do estoque do dia de um item: total do cadastro + reposições de hoje.
 * Sem reposição hoje, não há o que mostrar (null).
 */
export function textoEstoqueHoje(total: number, reposicaoHoje: number): string | null {
  if (reposicaoHoje === 0) return null;
  const n = Math.abs(reposicaoHoje);
  const parte =
    reposicaoHoje > 0 ? `+ ${n} ${n === 1 ? 'reposta' : 'repostas'}` : `− ${n} ${n === 1 ? 'retirada' : 'retiradas'}`;
  return `Hoje: ${total + reposicaoHoje} (${total} ${parte})`;
}

/** "35 de 40 livres" no novo aluguel: o total é o estoque do dia (cadastro + reposições de hoje). */
export function textoLivres(item: { quantidadeTotal: number; reposicaoHoje: number; quantidadeDisponivel: number }): string {
  if (item.quantidadeDisponivel <= 0) return 'nenhum livre';
  return `${item.quantidadeDisponivel} de ${item.quantidadeTotal + item.reposicaoHoje} livres`;
}
