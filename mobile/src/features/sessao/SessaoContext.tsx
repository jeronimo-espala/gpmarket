import { ReactNode, createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react';
import { UsuarioLogado, authApi } from '../../api/auth';
import { aoNaoAutorizado, definirToken } from '../../api/http';
import { tokenPushAtual } from '../../lib/notificacoes';
import { apagarToken, lerToken, lerUsuario, salvarToken, salvarUsuario } from '../../lib/sessao';

type Sessao = {
  usuario: UsuarioLogado | null;
  /** True até saber se há sessão salva; o app não mostra tela antes disso. */
  carregando: boolean;
  entrar: (usuario: string, senha: string) => Promise<void>;
  sair: () => Promise<void>;
};

const Contexto = createContext<Sessao | null>(null);

export function SessaoProvider({ children }: { children: ReactNode }) {
  const [usuario, setUsuario] = useState<UsuarioLogado | null>(null);
  const [carregando, setCarregando] = useState(true);

  const encerrarLocal = useCallback(async () => {
    definirToken(null);
    setUsuario(null);
    await apagarToken();
  }, []);

  // Qualquer 401 (token vencido, sessão removida ou senha trocada em outro lugar) derruba a sessão.
  useEffect(() => {
    aoNaoAutorizado(() => {
      encerrarLocal();
    });
  }, [encerrarLocal]);

  useEffect(() => {
    let ativo = true;
    (async () => {
      const [token, salvo] = await Promise.all([lerToken(), lerUsuario()]);
      if (!ativo) return;
      if (!token || !salvo) {
        if (token || salvo) await apagarToken();
        setCarregando(false);
        return;
      }
      // Abre logado já com o usuário salvo, mesmo sem rede.
      definirToken(token);
      setUsuario(salvo);
      setCarregando(false);

      try {
        const atual = await authApi.eu();
        if (!ativo) return;
        setUsuario(atual);
        salvarUsuario(atual);
      } catch {
        // 401 já limpou a sessão pelo aoNaoAutorizado; erro de rede (status 0) mantém o usuário salvo.
      }
    })();
    return () => {
      ativo = false;
    };
  }, []);

  const entrar = useCallback(async (login: string, senha: string) => {
    const r = await authApi.entrar(login.trim(), senha);
    definirToken(r.token);
    await Promise.all([salvarToken(r.token), salvarUsuario(r.usuario)]);
    setUsuario(r.usuario);
  }, []);

  const sair = useCallback(async () => {
    try {
      // Antes de largar a sessão: o servidor precisa dela para saber de quem remover o push.
      // Sem rede o token push pode demorar para sair: espera no máximo 3 s e segue sem ele.
      const tokenPush = await Promise.race([
        tokenPushAtual(),
        new Promise<null>((resolve) => setTimeout(() => resolve(null), 3000)),
      ]);
      await authApi.sair(tokenPush ?? undefined);
    } catch {
      // sem rede ou sessão já inválida: sai do mesmo jeito neste celular
    }
    await encerrarLocal();
  }, [encerrarLocal]);

  const valor = useMemo(() => ({ usuario, carregando, entrar, sair }), [usuario, carregando, entrar, sair]);
  return <Contexto.Provider value={valor}>{children}</Contexto.Provider>;
}

export function useSessao(): Sessao {
  const c = useContext(Contexto);
  if (!c) throw new Error('useSessao fora do SessaoProvider');
  return c;
}
