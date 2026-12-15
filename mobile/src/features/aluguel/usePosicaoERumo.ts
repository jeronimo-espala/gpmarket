import { useCallback, useState } from 'react';
import { useFocusEffect } from 'expo-router';
import * as Location from 'expo-location';
import { acompanharPosicao, ApiLocalizacao, EstadoPosicao } from './acompanharPosicao';

export type { EstadoPosicao };

const INDISPONIVEL: EstadoPosicao = { tipo: 'indisponivel' };
const CONFERIR_SERVICOS_MS = 5000;

const apiExpo: ApiLocalizacao = {
  permissao: () => Location.getForegroundPermissionsAsync(),
  pedirPermissao: () => Location.requestForegroundPermissionsAsync(),
  servicosLigados: () => Location.hasServicesEnabledAsync(),
  observarPosicao: (cb) =>
    Location.watchPositionAsync(
      // Sem o diálogo "ativar localização": ele pausa o app e, recusado, voltaria a cada abertura.
      { accuracy: Location.Accuracy.High, distanceInterval: 3, timeInterval: 2000, mayShowUserSettingsDialog: false },
      (l) => cb({ latitude: l.coords.latitude, longitude: l.coords.longitude }),
    ),
  observarRumo: (cb) => Location.watchHeadingAsync(cb),
};

/**
 * Posição e bússola deste celular, para o mapa até o cliente. A posição não sai do celular.
 * Liga só com a tela em foco; com o app no fundo o próprio expo-location pausa GPS e bússola.
 */
export function usePosicaoERumo(ligado: boolean): EstadoPosicao {
  const [estado, setEstado] = useState<EstadoPosicao>({ tipo: 'buscando' });

  useFocusEffect(
    useCallback(() => {
      if (!ligado) return;
      // Ao voltar para a tela, mantém a última posição em vez de piscar "buscando".
      return acompanharPosicao(
        apiExpo,
        (e) => setEstado((atual) => (e.tipo === 'buscando' && atual.tipo === 'ok' ? atual : e)),
        CONFERIR_SERVICOS_MS,
      );
    }, [ligado]),
  );

  return ligado ? estado : INDISPONIVEL;
}
