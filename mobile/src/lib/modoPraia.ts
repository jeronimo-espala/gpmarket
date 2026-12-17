import type { FormaPagamento } from '../api/alugueis';
import { reais } from './formato.ts';

export type ModoPraia = 'lotada' | 'tranquila';

export const ROTULO_MODO: Record<ModoPraia, string> = {
  lotada: 'Praia lotada',
  tranquila: 'Praia tranquila',
};

/** Qualquer valor que não seja "tranquila" (inclusive desconhecido) vale como lotada. */
export function modoDe(valor: string | null | undefined): ModoPraia {
  return valor === 'tranquila' ? 'tranquila' : 'lotada';
}

/** Para onde ir depois de criar o aluguel. */
export function destinoDepoisDeCriar(
  modo: ModoPraia,
  pagarAgora: boolean,
  forma: FormaPagamento,
): 'pix' | 'qr' | 'voltar' {
  if (modo === 'tranquila') return 'qr';
  return pagarAgora && forma === 'pix' ? 'pix' : 'voltar';
}

/** Texto do WhatsApp com o Pix; `chave` já vem formatada para mostrar. */
export function mensagemPixWhatsApp(p: {
  barracaNome: string;
  valor: number;
  chave: string;
  codigo: string;
  link?: string | null;
}): string {
  const linhas = [
    `Olá! Seu aluguel na ${p.barracaNome} ficou em ${reais(p.valor)}.`,
    '',
    `Pix: ${p.chave}`,
    '',
    'Ou use o Pix copia e cola:',
    p.codigo,
  ];
  if (p.link) linhas.push('', `Acompanhe seu aluguel: ${p.link}`);
  return linhas.join('\n');
}
