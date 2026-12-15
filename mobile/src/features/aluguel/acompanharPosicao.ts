// Sem react-native nem expo aqui: a API de localização chega de fora, para dar para testar no Node.
import { mudouRumo, rumoValido, type Ponto } from '../../lib/geo.ts';

export type EstadoPosicao =
  | { tipo: 'buscando' }
  | { tipo: 'indisponivel' } // sem permissão, localização do celular desligada ou erro
  | { tipo: 'ok'; posicao: Ponto; rumo: number | null };

type Assinatura = { remove(): void };

export type ApiLocalizacao = {
  permissao(): Promise<{ granted: boolean; canAskAgain: boolean }>;
  pedirPermissao(): Promise<{ granted: boolean }>;
  servicosLigados(): Promise<boolean>;
  /** Não pode abrir o diálogo "ativar localização" do Android: quem decide o aviso é a tela. */
  observarPosicao(cb: (p: Ponto) => void): Promise<Assinatura>;
  observarRumo(cb: (h: { trueHeading: number; magHeading: number }) => void): Promise<Assinatura>;
};

const INDISPONIVEL: EstadoPosicao = { tipo: 'indisponivel' };

/**
 * Liga posição e bússola e avisa cada estado novo. Pede a permissão no máximo uma vez.
 * Confere a cada `intervaloServicosMs` se a localização do celular continua ligada: desligada no
 * meio do uso, o GPS só para de mandar posição, sem erro nenhum. Devolve a função que desliga tudo.
 */
export function acompanharPosicao(
  api: ApiLocalizacao,
  avisar: (e: EstadoPosicao) => void,
  intervaloServicosMs: number,
): () => void {
  let parado = false;
  let ultimo: EstadoPosicao = { tipo: 'buscando' };
  let rumo: number | null = null; // pode chegar antes da primeira posição
  let conferencia: ReturnType<typeof setInterval> | null = null;
  const assinaturas: Assinatura[] = [];

  const emitir = (e: EstadoPosicao) => {
    if (parado) return;
    ultimo = e;
    avisar(e);
  };
  // Uma assinatura que chega depois de parar é desligada na hora.
  const guardar = (s: Assinatura) => (parado ? s.remove() : assinaturas.push(s));

  emitir(ultimo);

  (async () => {
    try {
      let permissao = await api.permissao();
      if (!permissao.granted && permissao.canAskAgain && !parado) {
        permissao = { ...permissao, ...(await api.pedirPermissao()) };
      }
      if (parado) return;
      if (!permissao.granted) return emitir(INDISPONIVEL);

      guardar(await api.observarPosicao((posicao) => emitir({ tipo: 'ok', posicao, rumo })));
      if (parado) return;

      const conferir = async () => {
        if (!(await api.servicosLigados())) emitir(INDISPONIVEL);
      };
      await conferir();
      if (parado) return;
      conferencia = setInterval(conferir, intervaloServicosMs);

      guardar(
        await api.observarRumo((h) => {
          const novo = rumoValido(h.trueHeading, h.magHeading);
          if (novo === null || !mudouRumo(rumo, novo)) return;
          rumo = novo;
          if (ultimo.tipo === 'ok') emitir({ ...ultimo, rumo });
        }),
      );
    } catch {
      emitir(INDISPONIVEL);
    }
  })();

  return () => {
    parado = true;
    assinaturas.forEach((s) => s.remove());
    if (conferencia) clearInterval(conferencia);
  };
}
