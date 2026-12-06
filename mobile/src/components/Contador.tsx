import { Pressable, StyleSheet, Text, View } from 'react-native';
import * as Haptics from 'expo-haptics';
import { colors, fonts, size, toque } from '../theme';

type Props = {
  valor: number;
  onChange: (v: number) => void;
  min?: number;
  max?: number;
  passo?: number;
  /** Texto depois do número, ex.: "h". */
  sufixo?: string;
  rotuloAcessivel: string;
};

/** − número + com botões de 56dp: fácil de acertar com o dedo molhado. */
export function Contador({ valor, onChange, min = 0, max = 9999, passo = 1, sufixo, rotuloAcessivel }: Props) {
  const mudar = (delta: number) => {
    const novo = Math.min(max, Math.max(min, valor + delta));
    if (novo !== valor) {
      Haptics.performAndroidHapticsAsync(Haptics.AndroidHaptics.Segment_Tick).catch(() => {});
      onChange(novo);
    }
  };

  return (
    <View
      style={styles.linha}
      accessible
      accessibilityRole="adjustable"
      accessibilityLabel={rotuloAcessivel}
      accessibilityValue={{ now: valor, min, max, text: `${valor}${sufixo ?? ''}` }}
      accessibilityActions={[{ name: 'increment' }, { name: 'decrement' }]}
      onAccessibilityAction={(e) => mudar(e.nativeEvent.actionName === 'increment' ? passo : -passo)}
    >
      <Botaozinho texto="−" onPress={() => mudar(-passo)} desabilitado={valor <= min} />
      <Text style={styles.valor}>
        {valor}
        {sufixo && <Text style={styles.sufixo}>{sufixo}</Text>}
      </Text>
      <Botaozinho texto="+" onPress={() => mudar(passo)} desabilitado={valor >= max} />
    </View>
  );
}

function Botaozinho({ texto, onPress, desabilitado }: { texto: string; onPress: () => void; desabilitado: boolean }) {
  return (
    <Pressable
      onPress={onPress}
      disabled={desabilitado}
      importantForAccessibility="no"
      android_ripple={{ color: 'rgba(14,42,71,0.2)', borderless: true }}
      style={({ pressed }) => [
        styles.botao,
        { opacity: desabilitado ? 0.3 : 1, backgroundColor: pressed ? colors.lona : colors.papel },
      ]}
    >
      <Text style={styles.sinal}>{texto}</Text>
    </Pressable>
  );
}

const styles = StyleSheet.create({
  linha: { flexDirection: 'row', alignItems: 'center', gap: 4 },
  botao: {
    width: toque.secundario,
    height: toque.secundario,
    borderRadius: toque.secundario / 2,
    borderWidth: 2,
    borderColor: colors.tinta,
    alignItems: 'center',
    justifyContent: 'center',
  },
  sinal: { fontFamily: fonts.titulo, fontSize: size.titulo, color: colors.tinta, lineHeight: 32 },
  valor: {
    fontFamily: fonts.numero,
    fontSize: size.grande,
    color: colors.tinta,
    minWidth: 72,
    textAlign: 'center',
    fontVariant: ['tabular-nums'],
  },
  sufixo: { fontFamily: fonts.titulo, fontSize: size.destaque },
});
