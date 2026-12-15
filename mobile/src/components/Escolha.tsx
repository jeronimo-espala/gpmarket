import { Pressable, StyleSheet, Text, View } from 'react-native';
import { colors, fonts, raio, toque } from '../theme';

type Opcao<T extends string> = { valor: T; rotulo: string };

type Props<T extends string> = {
  opcoes: Opcao<T>[];
  /** null: nenhuma opção marcada ainda. */
  valor: T | null;
  onChange: (v: T) => void;
  /** 48dp e sem margem embaixo: para usar dentro de uma linha da lista. */
  compacto?: boolean;
  /** Muitas opções: quebra em mais de uma linha, três por linha. */
  quebrar?: boolean;
};

/** Botões lado a lado para escolher uma opção (ex.: Hora / Diária / Período). */
export function Escolha<T extends string>({ opcoes, valor, onChange, compacto, quebrar }: Props<T>) {
  return (
    <View
      style={[styles.grupo, compacto && styles.grupoCompacto, quebrar && styles.grupoQuebra]}
      accessibilityRole="radiogroup"
    >
      {opcoes.map((o) => {
        const ativo = o.valor === valor;
        return (
          <Pressable
            key={o.valor}
            onPress={() => onChange(o.valor)}
            accessibilityRole="radio"
            accessibilityState={{ selected: ativo }}
            style={[
              styles.opcao,
              compacto && styles.opcaoCompacta,
              quebrar && styles.opcaoQuebra,
              ativo && styles.opcaoAtiva,
            ]}
          >
            <Text style={[styles.texto, compacto && styles.textoCompacto, ativo && styles.textoAtivo]}>{o.rotulo}</Text>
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
  grupoQuebra: { flexWrap: 'wrap' },
  opcaoQuebra: { flexBasis: '30%' },
  grupoCompacto: { marginBottom: 0, gap: 6 },
  opcaoCompacta: { minHeight: toque.minimo, borderWidth: 1.5 },
  textoCompacto: { fontSize: 17 },
  opcaoAtiva: { backgroundColor: colors.tinta },
  texto: { fontFamily: fonts.titulo, fontSize: 19, color: colors.tinta },
  textoAtivo: { color: colors.lona },
});
