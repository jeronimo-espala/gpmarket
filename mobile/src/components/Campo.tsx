import { Ref, useState } from 'react';
import { StyleSheet, Text, TextInput, TextInputInstance, TextInputProps, View } from 'react-native';
import { colors, fonts, raio, size, toque } from '../theme';

type Props = TextInputProps & {
  rotulo: string;
  /** Texto curto abaixo do campo; vira mensagem de erro quando `erro` é true. */
  ajuda?: string;
  erro?: boolean;
  /** Texto fixo antes do valor, ex.: "R$". */
  prefixo?: string;
  grande?: boolean;
  ref?: Ref<TextInputInstance>;
};

export function Campo({ ref, rotulo, ajuda, erro, prefixo, grande, style, onFocus, onBlur, ...props }: Props) {
  const [foco, setFoco] = useState(false);
  const corBorda = erro ? colors.sinal : foco ? colors.tinta : colors.linha;

  return (
    <View style={styles.bloco}>
      <Text style={styles.rotulo}>{rotulo}</Text>
      <View style={[styles.caixa, { borderColor: corBorda, borderWidth: foco || erro ? 2 : 1.5 }]}>
        {prefixo && <Text style={[styles.prefixo, grande && styles.prefixoGrande]}>{prefixo}</Text>}
        <TextInput
          ref={ref}
          placeholderTextColor={colors.tintaSuave}
          selectionColor={colors.tinta}
          cursorColor={colors.tinta}
          style={[styles.input, grande && styles.inputGrande, style]}
          onFocus={(e) => {
            setFoco(true);
            onFocus?.(e);
          }}
          onBlur={(e) => {
            setFoco(false);
            onBlur?.(e);
          }}
          {...props}
        />
      </View>
      {ajuda && <Text style={[styles.ajuda, erro && { color: colors.sinal }]}>{ajuda}</Text>}
    </View>
  );
}

const styles = StyleSheet.create({
  bloco: { marginBottom: 18 },
  rotulo: {
    fontFamily: fonts.textoForte,
    fontSize: size.pequeno,
    color: colors.tinta,
    marginBottom: 6,
  },
  caixa: {
    flexDirection: 'row',
    alignItems: 'center',
    backgroundColor: colors.papel,
    borderRadius: raio.campo,
    paddingHorizontal: 14,
    minHeight: toque.secundario,
  },
  prefixo: {
    fontFamily: fonts.titulo,
    fontSize: size.destaque,
    color: colors.tintaSuave,
    marginRight: 6,
  },
  prefixoGrande: { fontSize: size.titulo },
  input: {
    flex: 1,
    fontFamily: fonts.texto,
    fontSize: 17,
    color: colors.tinta,
    paddingVertical: 12,
  },
  inputGrande: { fontFamily: fonts.numero, fontSize: size.grande, paddingVertical: 6 },
  ajuda: { fontFamily: fonts.texto, fontSize: size.pequeno, color: colors.tintaSuave, marginTop: 6 },
});
