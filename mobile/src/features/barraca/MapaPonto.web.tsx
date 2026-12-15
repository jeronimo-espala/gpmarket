import { StyleSheet, Text, View } from 'react-native';
import { colors, fonts } from '../../theme';
import type { Ponto } from './MapaPonto';

export type { Ponto };

/** O react-native-maps não roda na web: mostra só as coordenadas. */
export function MapaPonto({ ponto }: {
  ponto: Ponto;
  satelite?: boolean;
  precisao?: number | null;
  onMover?: (p: Ponto) => void;
}) {
  return (
    <View style={[StyleSheet.absoluteFill, { alignItems: 'center', justifyContent: 'center', backgroundColor: colors.linha }]}>
      <Text style={{ fontFamily: fonts.textoMedio, color: colors.tinta }}>
        {ponto.latitude.toFixed(6)}, {ponto.longitude.toFixed(6)}
      </Text>
    </View>
  );
}
