import { StyleSheet, Text, View } from 'react-native';
import { MaterialCommunityIcons } from '@expo/vector-icons';
import { colors, fonts, raio, size } from '../theme';

type Props = { texto: string; tipo?: 'erro' | 'info' };

/** Mensagem no corpo da tela: diz o que aconteceu e o que fazer. */
export function Aviso({ texto, tipo = 'erro' }: Props) {
  const erro = tipo === 'erro';
  return (
    <View
      style={[styles.caixa, { borderLeftColor: erro ? colors.sinal : colors.lona }]}
      accessibilityRole="alert"
    >
      <MaterialCommunityIcons
        name={erro ? 'alert-circle' : 'information'}
        size={22}
        color={erro ? colors.sinal : colors.lonaEscura}
      />
      <Text style={styles.texto}>{texto}</Text>
    </View>
  );
}

const styles = StyleSheet.create({
  caixa: {
    flexDirection: 'row',
    gap: 10,
    alignItems: 'flex-start',
    backgroundColor: colors.papel,
    borderLeftWidth: 5,
    borderRadius: raio.campo,
    padding: 14,
    marginBottom: 16,
  },
  texto: { flex: 1, fontFamily: fonts.textoMedio, fontSize: size.corpo, color: colors.tinta, lineHeight: 22 },
});
