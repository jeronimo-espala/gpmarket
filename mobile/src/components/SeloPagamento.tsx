import { StyleSheet, Text, View } from 'react-native';
import { MaterialCommunityIcons } from '@expo/vector-icons';
import type { Situacao } from '../lib/pagamento';
import { colors, fonts, size } from '../theme';

const SELO: Record<Situacao, { texto: string; icone: 'check-circle' | 'clock-outline' | 'alert-circle'; fundo: string; cor: string }> = {
  pago: { texto: 'PAGO', icone: 'check-circle', fundo: colors.pago, cor: colors.papel },
  noFim: { texto: 'PAGA NO FIM', icone: 'clock-outline', fundo: colors.lona, cor: colors.tinta },
  aReceber: { texto: 'A RECEBER', icone: 'alert-circle', fundo: colors.sinal, cor: colors.papel },
};

export function rotuloSituacao(s: Situacao): string {
  return SELO[s].texto.toLowerCase();
}

/** Pílula cheia, legível de longe: verde pago, amarelo paga no fim, vermelho a receber. */
export function SeloPagamento({ situacao, grande = false }: { situacao: Situacao; grande?: boolean }) {
  const s = SELO[situacao];
  return (
    <View style={[styles.selo, grande && styles.grande, { backgroundColor: s.fundo }]} accessible={false}>
      <MaterialCommunityIcons name={s.icone} size={grande ? 20 : 16} color={s.cor} />
      <Text style={[styles.texto, grande && styles.textoGrande, { color: s.cor }]}>{s.texto}</Text>
    </View>
  );
}

const styles = StyleSheet.create({
  selo: {
    flexDirection: 'row',
    alignItems: 'center',
    alignSelf: 'flex-start',
    gap: 4,
    paddingHorizontal: 10,
    paddingVertical: 4,
    borderRadius: 999,
  },
  grande: { paddingHorizontal: 14, paddingVertical: 7, gap: 6 },
  texto: { fontFamily: fonts.titulo, fontSize: size.pequeno + 1, letterSpacing: 0.6 },
  textoGrande: { fontSize: size.destaque },
});
