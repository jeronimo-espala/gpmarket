import { ReactNode } from 'react';
import { KeyboardAvoidingView, Pressable, StyleSheet, Text, View } from 'react-native';
import { useSafeAreaInsets } from 'react-native-safe-area-context';
import { MaterialCommunityIcons } from '@expo/vector-icons';
import { colors, fonts, size, space, toque } from '../theme';

type Props = {
  titulo: string;
  subtitulo?: string;
  onVoltar?: () => void;
  /** Ação no canto direito do cabeçalho (ex.: ícone de editar). */
  acao?: ReactNode;
  children: ReactNode;
  /** Área fixa no rodapé, no alcance do polegar. */
  rodape?: ReactNode;
};

export function Tela({ titulo, subtitulo, onVoltar, acao, children, rodape }: Props) {
  const insets = useSafeAreaInsets();
  return (
    <KeyboardAvoidingView behavior="padding" style={[styles.tela, { paddingTop: insets.top }]}>
      <Cabecalho titulo={titulo} subtitulo={subtitulo} onVoltar={onVoltar} acao={acao} />
      <View style={{ flex: 1 }}>{children}</View>
      {rodape && <View style={[styles.rodape, { paddingBottom: insets.bottom + space.md }]}>{rodape}</View>}
    </KeyboardAvoidingView>
  );
}

export function Cabecalho({ titulo, subtitulo, onVoltar, acao }: Omit<Props, 'children' | 'rodape'>) {
  return (
    <View style={styles.cabecalho}>
      {onVoltar && (
        <Pressable
          onPress={onVoltar}
          accessibilityRole="button"
          accessibilityLabel="Voltar"
          hitSlop={8}
          style={styles.voltar}
          android_ripple={{ color: 'rgba(14,42,71,0.15)', borderless: true }}
        >
          <MaterialCommunityIcons name="arrow-left" size={26} color={colors.tinta} />
        </Pressable>
      )}
      <View style={{ flex: 1 }}>
        <Text style={styles.titulo} numberOfLines={1} accessibilityRole="header">
          {titulo}
        </Text>
        {subtitulo && (
          <Text style={styles.subtitulo} numberOfLines={1}>
            {subtitulo}
          </Text>
        )}
      </View>
      {acao}
    </View>
  );
}

export function IconeAcao({
  icone,
  rotulo,
  onPress,
  desabilitado = false,
}: {
  icone: keyof typeof MaterialCommunityIcons.glyphMap;
  rotulo: string;
  onPress: () => void;
  desabilitado?: boolean;
}) {
  return (
    <Pressable
      onPress={onPress}
      disabled={desabilitado}
      accessibilityState={{ disabled: desabilitado }}
      accessibilityRole="button"
      accessibilityLabel={rotulo}
      style={[styles.voltar, desabilitado && { opacity: 0.4 }]}
      android_ripple={{ color: 'rgba(14,42,71,0.15)', borderless: true }}
    >
      <MaterialCommunityIcons name={icone} size={24} color={colors.tinta} />
    </Pressable>
  );
}

const styles = StyleSheet.create({
  tela: { flex: 1, backgroundColor: colors.areia },
  cabecalho: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: space.xs,
    paddingHorizontal: space.sm,
    paddingTop: space.sm,
    paddingBottom: space.md,
  },
  voltar: {
    width: toque.minimo,
    height: toque.minimo,
    alignItems: 'center',
    justifyContent: 'center',
  },
  titulo: {
    fontFamily: fonts.titulo,
    fontSize: size.titulo,
    color: colors.tinta,
    paddingHorizontal: space.sm,
  },
  subtitulo: {
    fontFamily: fonts.textoMedio,
    fontSize: size.pequeno,
    color: colors.tintaSuave,
    paddingHorizontal: space.sm,
  },
  rodape: { paddingHorizontal: space.md, paddingTop: space.sm, gap: space.sm },
});
