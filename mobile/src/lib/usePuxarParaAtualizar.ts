import { useCallback, useState } from 'react';

/**
 * Estado do RefreshControl ligado só ao gesto de puxar.
 * As recargas automáticas (ao voltar o foco, a cada intervalo) não mexem nele: no Android,
 * ligar e desligar o `refreshing` durante a animação de voltar deixa o ícone preso na tela.
 */
export function usePuxarParaAtualizar(carregar: () => Promise<unknown>) {
  const [puxando, setPuxando] = useState(false);
  const aoPuxar = useCallback(async () => {
    setPuxando(true);
    try {
      await carregar();
    } finally {
      setPuxando(false);
    }
  }, [carregar]);
  return { puxando, aoPuxar };
}
