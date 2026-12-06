import { useEffect, useState } from 'react';
import type { Aluguel, AluguelItem } from '../api/alugueis';

/** Hora atual que se atualiza sozinha: o cronômetro das fichas. */
export function useAgora(intervaloMs = 15000): number {
  const [agora, setAgora] = useState(Date.now);
  useEffect(() => {
    const t = setInterval(() => setAgora(Date.now()), intervaloMs);
    return () => clearInterval(t);
  }, [intervaloMs]);
  return agora;
}

/** "45min", "1h05", "2d 3h". */
export function duracao(ms: number): string {
  const min = Math.max(0, Math.floor(ms / 60000));
  if (min < 60) return `${min}min`;
  const h = Math.floor(min / 60);
  if (h < 24) return `${h}h${String(min % 60).padStart(2, '0')}`;
  return `${Math.floor(h / 24)}d ${h % 24}h`;
}

/** "10:35" de hoje, ou "03/12 10:35" de outro dia. */
export function horario(iso: string, agora = Date.now()): string {
  const d = new Date(iso);
  const hm = d.toLocaleTimeString('pt-BR', { hour: '2-digit', minute: '2-digit' });
  const hoje = new Date(agora).toDateString() === d.toDateString();
  return hoje ? hm : `${d.toLocaleDateString('pt-BR', { day: '2-digit', month: '2-digit' })} ${hm}`;
}

// Mesma regra de backend/Services/CalculoAluguel.cs: unidades de tempo iniciadas, no mínimo 1.
const horasPorUnidade = (i: Pick<AluguelItem, 'modalidade' | 'duracaoHoras'>) =>
  i.modalidade === 'hora' ? 1 : i.modalidade === 'diaria' ? 24 : (i.duracaoHoras ?? 1);

export function unidades(i: Pick<AluguelItem, 'modalidade' | 'duracaoHoras'>, horas: number): number {
  const u = Math.ceil(Math.round((Math.max(0, horas) / horasPorUnidade(i)) * 1e6) / 1e6);
  return Math.max(1, u);
}

/** Valor que a API calcularia se o aluguel fosse encerrado em `fim`: para o cronômetro andar sem recarregar. */
export function valorAte(itens: AluguelItem[], inicioIso: string, fim = Date.now()): number {
  const horas = (fim - new Date(inicioIso).getTime()) / 3600000;
  return itens.reduce((s, i) => s + i.valorUnitario * i.quantidade * unidades(i, horas), 0);
}

/**
 * Até quando o tempo conta (mesma regra de Aluguel.FimDaCobranca na API): o pedido de
 * encerramento do cliente, o fim do aluguel ou agora.
 */
export function fimDaCobranca(
  a: Pick<Aluguel, 'encerramentoSolicitadoEm' | 'finalizadoEm'>,
  agora = Date.now(),
): number {
  const fim = a.encerramentoSolicitadoEm ?? a.finalizadoEm;
  return fim ? Math.min(new Date(fim).getTime(), agora) : agora;
}

/** Itens de período ou diária cujo primeiro bloco já passou: o valor subiu. */
export function passouDoBloco(itens: AluguelItem[], inicioIso: string, agora = Date.now()): AluguelItem[] {
  const horas = (agora - new Date(inicioIso).getTime()) / 3600000;
  return itens.filter((i) => i.modalidade !== 'hora' && unidades(i, horas) > 1);
}
