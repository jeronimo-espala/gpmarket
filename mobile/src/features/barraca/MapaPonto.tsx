import { useEffect, useRef } from 'react';
import { StyleSheet } from 'react-native';
import MapView, { Marker } from 'react-native-maps';
import { CirculoPrecisao } from '../aluguel/CirculoPrecisao';
import { colors } from '../../theme';

export type Ponto = { latitude: number; longitude: number };

type Props = {
  ponto: Ponto;
  satelite?: boolean;
  /** Precisão do GPS em metros: desenha o círculo em volta do pino (localização do cliente). */
  precisao?: number | null;
  /** Arrastar o pino ou tocar no mapa move o ponto. */
  onMover?: (p: Ponto) => void;
};

// ~150 m de lado: dá para ver a faixa de areia e o calçadão em volta do pino.
const ZOOM = { latitudeDelta: 0.0015, longitudeDelta: 0.0015 };

/** Mapa com o ponto exato da barraca. Separado para o app web usar outra versão (MapaPonto.web.tsx). */
export function MapaPonto({ ponto, satelite, precisao = null, onMover }: Props) {
  const mapa = useRef<MapView>(null);

  // Mapa livre para arrastar; só recentraliza quando o ponto muda (GPS, toque ou pino arrastado).
  useEffect(() => {
    mapa.current?.animateToRegion({ ...ponto, ...ZOOM }, 350);
  }, [ponto]);

  return (
    <MapView
      ref={mapa}
      style={StyleSheet.absoluteFill}
      initialRegion={{ ...ponto, ...ZOOM }}
      mapType={satelite ? 'hybrid' : 'standard'}
      onPress={onMover && ((e) => onMover(e.nativeEvent.coordinate))}
      toolbarEnabled={false}
      rotateEnabled={false}
      pitchEnabled={false}
      accessibilityLabel={onMover ? "Mapa com o ponto marcado. Toque ou arraste o pino para ajustar." : "Mapa com o ponto marcado."}
    >
      <CirculoPrecisao centro={ponto} precisao={precisao} />
      <Marker
        coordinate={ponto}
        draggable={!!onMover}
        pinColor={colors.lona}
        onDragEnd={onMover && ((e) => onMover(e.nativeEvent.coordinate))}
      />
    </MapView>
  );
}
