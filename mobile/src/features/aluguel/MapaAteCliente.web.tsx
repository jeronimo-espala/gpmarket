import { StyleProp, View, ViewStyle } from 'react-native';
import type { Ponto } from '../../lib/geo';
import { MapaPonto } from '../barraca/MapaPonto';

/** O react-native-maps não roda na web: mostra só o ponto do cliente (o MapaPonto.web mostra as coordenadas). */
export function MapaAteCliente({
  cliente,
  estiloMapa,
}: {
  cliente: Ponto;
  precisao: number | null;
  estiloMapa: StyleProp<ViewStyle>;
}) {
  return (
    <View style={estiloMapa}>
      <MapaPonto ponto={cliente} />
    </View>
  );
}
