import { Pressable, StyleSheet, Text, View } from 'react-native';
import { colors, fonts, raio, toque } from '../theme';

type Opcao<T extends string> = { valor: T; rotulo: string };

type Props<T extends string> = {
  opcoes: Opcao<T>[];
  valor: T;
  onChange: (v: T) => void;
};

/** Botões lado a lado para escolher uma opção (ex.: Hora / Diária / Período). */
export function Escolha<T extends string>({ opcoes, valor, onChange }: Props<T>) {
  return (
    <View style={styles.grupo} accessibilityRole="radiogroup">
      {opcoes.map((o) => {
        const ativo = o.valor === valor;
        return (
          <Pressable
            key={o.valor}
            onPress={() => onChange(o.valor)}
            accessibilityRole="radio"
            accessibilityState={{ selected: ativo }}
            style={[styles.opcao, ativo && styles.opcaoAtiva]}
          >
            <Text style={[styles.texto, ativo && styles.textoAtivo]}>{o.rotulo}</Text>
          </Pressable>
        );
      })}
    </View>
  );
}

const styles = StyleSheet.create({
  grupo: { flexDirection: 'row', gap: 8, marginBottom: 18 },
  opcao: {
    flex: 1,
    minHeight: toque.secundario,
    borderRadius: raio.campo,
    borderWidth: 2,
    borderColor: colors.tinta,
    backgroundColor: colors.papel,
    alignItems: 'center',
    justifyContent: 'center',
  },
  opcaoAtiva: { backgroundColor: colors.tinta },
  texto: { fontFamily: fonts.titulo, fontSize: 19, color: colors.tinta },
  textoAtivo: { color: colors.lona },
});
