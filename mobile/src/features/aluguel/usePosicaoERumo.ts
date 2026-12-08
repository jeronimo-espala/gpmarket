import { useCallback, useEffect, useRef, useState } from 'react';
import { AppState } from 'react-native';
import { useFocusEffect } from 'expo-router';
import * as Location from 'expo-location';
import { mudouRumo, Ponto, rumoValido } from '../../lib/geo';

export type EstadoPosicao =
  | { tipo: 'buscando' }
  | { tipo: 'indisponivel' } // sem permissão, GPS desligado ou erro
  | { tipo: 'ok'; posicao: Ponto; rumo: number | null };

const INDISPONIVEL: EstadoPosicao = { tipo: 'indisponivel' };

/**
 * Posição e bússola deste celular, para o mapa até o cliente.
 * Fica ligado só com a tela em foco e o app na frente (bateria). A posição não sai do celular.
 */
export function usePosicaoERumo(ligado: boolean): EstadoPosicao {
  const [estado, setEstado] = useState<EstadoPosicao>({ tipo: 'buscando' });
  const [naFrente, setNaFrente] = useState(AppState.currentState === 'active');
  // O rumo pode chegar antes da primeira posição: guardado aqui, não se perde.
  const rumo = useRef<number | null>(null);

  useEffect(() => {
    const s = AppState.addEventListener('change', (st) => setNaFrente(st === 'active'));
    return () => s.remove();
  }, []);

  useFocusEffect(
    useCallback(() => {
      if (!ligado || !naFrente) return;

      let cancelado = false;
      const assinaturas: Location.LocationSubscription[] = [];
      // Uma assinatura que chega depois da limpeza é desligada na hora.
      const guardar = (s: Location.LocationSubscription) => (cancelado ? s.remove() : assinaturas.push(s));
      const falhar = () => {
        if (!cancelado) setEstado(INDISPONIVEL);
      };

      setEstado((e) => (e.tipo === 'ok' ? e : { tipo: 'buscando' }));

      (async () => {
        try {
          const permissao = await Location.requestForegroundPermissionsAsync();
          if (cancelado) return;
          if (permissao.status !== 'granted') return falhar();

          guardar(
            await Location.watchPositionAsync(
              { accuracy: Location.Accuracy.High, distanceInterval: 3, timeInterval: 2000 },
              (loc) => {
                if (cancelado) return;
                const { latitude, longitude } = loc.coords;
                setEstado({ tipo: 'ok', posicao: { latitude, longitude }, rumo: rumo.current });
              },
              falhar,
            ),
          );
        } catch {
          // watchPositionAsync rejeita quando a localização do celular está desligada
          return falhar();
        }

        try {
          guardar(
            await Location.watchHeadingAsync((h) => {
              const novo = rumoValido(h.trueHeading, h.magHeading);
              if (cancelado || novo === null || !mudouRumo(rumo.current, novo)) return;
              rumo.current = novo;
              setEstado((e) => (e.tipo === 'ok' ? { ...e, rumo: novo } : e));
            }),
          );
        } catch {
          // sem bússola: o mapa fica com o norte para cima
        }
      })();

      return () => {
        cancelado = true;
        assinaturas.forEach((s) => s.remove());
      };
    }, [ligado, naFrente]),
  );

  return ligado ? estado : INDISPONIVEL;
}
