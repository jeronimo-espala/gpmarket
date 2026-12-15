import { useEffect, useRef, useState } from 'react';
import { StyleProp, StyleSheet, Text, View, ViewStyle } from 'react-native';
import MapView, { Marker, Polyline } from 'react-native-maps';
import {
  altitudeParaZoom,
  centroEntre,
  distanciaMetros,
  metrosParaEnquadrar,
  Ponto,
  textoDistancia,
  zoomParaEnquadrar,
} from '../../lib/geo';
import { colors, fonts, size, space } from '../../theme';
import { MapaPonto } from '../barraca/MapaPonto';
import { CirculoPrecisao } from './CirculoPrecisao';
import { usePosicaoERumo } from './usePosicaoERumo';

type Props = {
  cliente: Ponto;
  /** Precisão que o celular do cliente informou, em metros: vira o círculo em volta do pino. */
  precisao: number | null;
  /** Estilo da caixa do mapa na tela (altura, borda). */
  estiloMapa: StyleProp<ViewStyle>;
};

const ALTURA_MAPA = 200; // a mesma do styles.mapa da tela do aluguel

/**
 * Este celular e o cliente no mesmo mapa, que gira com a bússola:
 * o topo da tela é para onde a pessoa está virada, então o lado do pino é o lado para ir.
 */
export function MapaAteCliente({ cliente, precisao, estiloMapa }: Props) {
  const estado = usePosicaoERumo(true);
  const mapa = useRef<MapView>(null);

  const ok = estado.tipo === 'ok' ? estado : null;
  const camera = ok && cameraPara(ok.posicao, cliente, precisao, ok.rumo);

  // Anda e gira a cada posição ou rumo novo (o hook só avisa o rumo quando muda 5° ou mais).
  useEffect(() => {
    if (ok) mapa.current?.animateCamera(cameraPara(ok.posicao, cliente, precisao, ok.rumo), { duration: 300 });
  }, [ok, cliente, precisao]);

  if (!ok || !camera) {
    return (
      <>
        <View style={estiloMapa}>
          <MapaPonto ponto={cliente} precisao={precisao} />
        </View>
        {estado.tipo === 'indisponivel' && (
          <Text style={styles.nota}>Ative a localização para ver o caminho até o cliente.</Text>
        )}
      </>
    );
  }

  return (
    <>
      <Text style={styles.distancia} accessibilityLiveRegion="polite">
        {textoDistancia(distanciaMetros(ok.posicao, cliente))}
      </Text>
      <View style={estiloMapa}>
        <MapView
          ref={mapa}
          style={StyleSheet.absoluteFill}
          initialCamera={camera}
          scrollEnabled={false}
          zoomEnabled={false}
          rotateEnabled={false}
          pitchEnabled={false}
          toolbarEnabled={false}
          accessibilityLabel="Mapa com você e o cliente. O topo do mapa é para onde você está virado."
        >
          <CirculoPrecisao centro={cliente} precisao={precisao} />
          <Polyline coordinates={[ok.posicao, cliente]} strokeColor={colors.tinta} strokeWidth={3} lineDashPattern={[8, 6]} />
          <Marker coordinate={cliente} pinColor={colors.lona} />
          <MarcadorVoce ponto={ok.posicao} />
        </MapView>
      </View>
    </>
  );
}

function cameraPara(posicao: Ponto, cliente: Ponto, precisao: number | null, rumo: number | null) {
  const metros = metrosParaEnquadrar(distanciaMetros(posicao, cliente), precisao);
  const zoom = zoomParaEnquadrar(metros, cliente.latitude, ALTURA_MAPA);
  return {
    center: centroEntre(posicao, cliente),
    heading: rumo ?? 0, // sem bússola: norte para cima
    pitch: 0,
    zoom, // Google Maps (Android)
    altitude: altitudeParaZoom(zoom, cliente.latitude, ALTURA_MAPA), // mapa da Apple (iPhone)
  };
}

/** Bolinha "você". Marcador feito com View: no Android desenha uma vez e depois para de acompanhar (economiza CPU). */
function MarcadorVoce({ ponto }: { ponto: Ponto }) {
  const [desenhando, setDesenhando] = useState(true);
  useEffect(() => {
    const t = setTimeout(() => setDesenhando(false), 500);
    return () => clearTimeout(t);
  }, []);
  return (
    <Marker coordinate={ponto} anchor={{ x: 0.5, y: 0.5 }} tracksViewChanges={desenhando}>
      <View style={styles.voce} />
    </Marker>
  );
}

const styles = StyleSheet.create({
  distancia: { fontFamily: fonts.titulo, fontSize: size.destaque, color: colors.tinta, marginBottom: space.sm },
  nota: { fontFamily: fonts.texto, fontSize: size.pequeno, lineHeight: 20, color: colors.tintaSuave, marginBottom: space.sm },
  voce: {
    width: 18,
    height: 18,
    borderRadius: 9,
    backgroundColor: colors.tinta,
    borderWidth: 3,
    borderColor: colors.papel,
  },
});
