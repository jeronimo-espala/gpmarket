import { ReactNode } from 'react';
import { ActivityIndicator, Pressable, StyleSheet, Text, View, ViewStyle } from 'react-native';
import { colors, fonts, raio, size, toque } from '../theme';

type Variante = 'principal' | 'escuro' | 'contorno' | 'perigo';

type Props = {
  titulo: string;
  onPress: () => void;
  variante?: Variante;
  carregando?: boolean;
  desabilitado?: boolean;
  /** Conteúdo à direita do título, ex.: o valor total do aluguel. */
  extra?: ReactNode;
  style?: ViewStyle;
};

const fundo: Record<Variante, string> = {
  principal: colors.lona,
  escuro: colors.tinta,
  contorno: 'transparent',
  perigo: 'transparent',
};
const texto: Record<Variante, string> = {
  principal: colors.tinta,
  escuro: colors.papel,
  contorno: colors.tinta,
  perigo: colors.sinal,
};

export function Botao({
  titulo,
  onPress,
  variante = 'principal',
  carregando,
  desabilitado,
  extra,
  style,
}: Props) {
  const inativo = desabilitado || carregando;
  const alto = variante === 'principal' || variante === 'escuro';

  return (
    <Pressable
      onPress={onPress}
      disabled={inativo}
      accessibilityRole="button"
      accessibilityState={{ disabled: !!inativo, busy: !!carregando }}
      android_ripple={{ color: 'rgba(14,42,71,0.15)' }}
      style={({ pressed }) => [
        styles.base,
        {
          minHeight: alto ? toque.principal : toque.minimo,
          backgroundColor: fundo[variante],
          borderWidth: variante === 'contorno' ? 2 : 0,
          opacity: desabilitado ? 0.45 : 1,
          transform: [{ scale: pressed ? 0.98 : 1 }],
        },
        style,
      ]}
    >
      {carregando ? (
        <ActivityIndicator color={texto[variante]} />
      ) : (
        <View style={styles.linha}>
          <Text style={[alto ? styles.tituloAlto : styles.tituloBaixo, { color: texto[variante] }]}>
            {titulo}
          </Text>
          {extra}
        </View>
      )}
    </Pressable>
  );
}

const styles = StyleSheet.create({
  base: {
    borderRadius: raio.botao,
    borderColor: colors.tinta,
    justifyContent: 'center',
    paddingHorizontal: 20,
    overflow: 'hidden',
  },
  linha: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'center',
    gap: 12,
  },
  tituloAlto: { fontFamily: fonts.titulo, fontSize: 22, letterSpacing: 0.2 },
  tituloBaixo: { fontFamily: fonts.textoForte, fontSize: size.corpo },
});
