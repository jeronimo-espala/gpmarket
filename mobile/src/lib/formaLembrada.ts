import * as SecureStore from 'expo-secure-store';
import type { FormaPagamento } from '../api/alugueis';
import { FORMAS } from './pagamento';

// Última forma de pagamento usada neste aparelho: o novo aluguel já vem com ela marcada.
// Fica no aparelho, não no banco. Na web o SecureStore não existe: falha em silêncio.
const CHAVE = 'gpmarket.ultimaForma';

export async function lerUltimaForma(): Promise<FormaPagamento | null> {
  try {
    const v = await SecureStore.getItemAsync(CHAVE);
    return FORMAS.find((f) => f.valor === v)?.valor ?? null;
  } catch {
    return null;
  }
}

export async function salvarUltimaForma(f: FormaPagamento): Promise<void> {
  try {
    await SecureStore.setItemAsync(CHAVE, f);
  } catch {
    // sem cofre: só não lembra
  }
}
