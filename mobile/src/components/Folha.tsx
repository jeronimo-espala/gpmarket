import { ReactNode, useEffect, useRef } from 'react';
import {
  AccessibilityInfo,
  Animated,
  Easing,
  KeyboardAvoidingView,
  Modal,
  Pressable,
  ScrollView,
  StyleSheet,
  Text,
  View,
} from 'react-native';
import { useSafeAreaInsets } from 'react-native-safe-area-context';
import { colors, fonts, raio, size, space } from '../theme';

type Props = {
  visivel: boolean;
  titulo: string;
  onFechar: () => void;
  children: ReactNode;
  /** Botões fixos no rodapé, sempre visíveis acima do teclado. */
  rodape?: ReactNode;
};

/** Painel que sobe de baixo: edição rápida sem sair da tela. */
export function Folha({ visivel, titulo, onFechar, children, rodape }: Props) {
  const insets = useSafeAreaInsets();
  const sobe = useRef(new Animated.Value(0)).current;

  useEffect(() => {
    if (!visivel) {
      sobe.setValue(0);
      return;
    }
    AccessibilityInfo.isReduceMotionEnabled().then((reduzir) => {
      Animated.timing(sobe, {
        toValue: 1,
        duration: reduzir ? 0 : 260,
        easing: Easing.out(Easing.cubic),
        useNativeDriver: true,
      }).start();
    });
  }, [visivel, sobe]);

  const translateY = sobe.interpolate({ inputRange: [0, 1], outputRange: [400, 0] });

  return (
    <Modal
      visible={visivel}
      transparent
      animationType="fade"
      statusBarTranslucent
      navigationBarTranslucent
      onRequestClose={onFechar}
    >
      <KeyboardAvoidingView behavior="padding" style={styles.fundo}>
        <Pressable
          style={StyleSheet.absoluteFill}
          onPress={onFechar}
          accessibilityRole="button"
          accessibilityLabel="Fechar"
        />
        <Animated.View
          style={[styles.folha, { paddingBottom: insets.bottom + space.md, transform: [{ translateY }] }]}
        >
          <View style={styles.alca} />
          <Text style={styles.titulo} accessibilityRole="header">
            {titulo}
          </Text>
          <ScrollView
            keyboardShouldPersistTaps="handled"
            contentContainerStyle={{ paddingBottom: space.sm }}
            style={{ flexGrow: 0 }}
          >
            {children}
          </ScrollView>
          {rodape && <View style={styles.rodape}>{rodape}</View>}
        </Animated.View>
      </KeyboardAvoidingView>
    </Modal>
  );
}

const styles = StyleSheet.create({
  fundo: { flex: 1, justifyContent: 'flex-end', backgroundColor: colors.veu },
  folha: {
    backgroundColor: colors.areia,
    borderTopLeftRadius: raio.folha,
    borderTopRightRadius: raio.folha,
    paddingHorizontal: space.md + 4,
    paddingTop: 10,
    maxHeight: '92%',
  },
  alca: {
    alignSelf: 'center',
    width: 44,
    height: 5,
    borderRadius: 3,
    backgroundColor: colors.linha,
    marginBottom: 14,
  },
  titulo: {
    fontFamily: fonts.titulo,
    fontSize: size.titulo,
    color: colors.tinta,
    marginBottom: space.md,
  },
  rodape: { gap: space.sm, paddingTop: space.sm },
});
