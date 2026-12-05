import { createContext, useContext } from 'react';
import { Barraca } from '../../api/barracas';

export const BarracaContext = createContext<Barraca | null>(null);

/** Barraca aberta nas abas (Na rua, Histórico, Tabela). */
export function useBarraca(): Barraca {
  const b = useContext(BarracaContext);
  if (!b) throw new Error('useBarraca fora de BarracaContext');
  return b;
}
