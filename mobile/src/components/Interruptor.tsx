import { Pressable, StyleSheet, Switch, Text, View } from 'react-native';
import { colors, fonts, size, toque } from '../theme';

type Props = {
  rotulo: string;
  descricao?: string;
  valor: boolean;
  onChange: (v: boolean) => void;
};

/** Linha inteira tocável (não só o switch), com explicação do efeito. */
export function Interruptor({ rotulo, descricao, valor, onChange }: Props) {
  return (
    <Pressable
      onPress={() => onChange(!valor)}
      accessibilityRole="switch"
      accessibilityState={{ checked: valor }}
      accessibilityLabel={rotulo}
      accessibilityHint={descricao}
      style={styles.linha}
    >
      <View style={{ flex: 1 }}>
        <Text style={styles.rotulo}>{rotulo}</Text>
        {descricao && <Text style={styles.descricao}>{descricao}</Text>}
      </View>
      <Switch
        value={valor}
        onValueChange={onChange}
        trackColor={{ false: colors.linha, true: colors.tinta }}
        thumbColor={valor ? colors.lona : colors.papel}
        importantForAccessibility="no"
      />
    </Pressable>
  );
}

const styles = StyleSheet.create({
  linha: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 12,
    minHeight: toque.secundario,
    marginBottom: 18,
  },
  rotulo: { fontFamily: fonts.textoForte, fontSize: size.corpo, color: colors.tinta },
  descricao: { fontFamily: fonts.texto, fontSize: size.pequeno, color: colors.tintaSuave, marginTop: 2 },
});
