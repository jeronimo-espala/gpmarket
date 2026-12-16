import { Pressable, StyleSheet, Text, View } from 'react-native';
import { MaterialCommunityIcons } from '@expo/vector-icons';
import type { Aluguel } from '../../api/alugueis';
import { Toldo } from '../../components/Toldo';
import { reais } from '../../lib/formato';
import { aReceber } from '../../lib/pagamento';
import { duracao, fimDaCobranca, horario, passouDoBloco, valorAte } from '../../lib/tempo';
import { colors, fonts, size, space } from '../../theme';

/** localizacao: se a barraca usa a localização do cliente (senão a linha de localização some). */
type Props = { aluguel: Aluguel; agora: number; localizacao: boolean; onPress: () => void };

/** "2 Guarda-sol, 4 Cadeira de praia". */
export const resumoItens = (a: Pick<Aluguel, 'itens'>) => a.itens.map((i) => `${i.quantidade} ${i.nome}`).join(', ');

/** Como chamar o aluguel nas listas: o nome do cliente, se o dono anotou; senão, o que ele levou. */
export const nomeDoAluguel = (a: Pick<Aluguel, 'clienteNome' | 'itens'>) => a.clienteNome ?? resumoItens(a);

/**
 * Ficha de um aluguel ativo: o canhoto que o dono olharia para saber quanto cobrar.
 * Toldo listrado no topo, tempo e valor correndo em números grandes.
 */
export function FichaAluguel({ aluguel, agora, localizacao, onPress }: Props) {
  // Se o cliente pediu para encerrar, tempo e valor ficam parados na hora do pedido.
  const pedido = aluguel.encerramentoSolicitadoEm;
  const fim = fimDaCobranca(aluguel, agora);
  const tempo = duracao(fim - new Date(aluguel.iniciadoEm).getTime());
  const valor = valorAte(aluguel.itens, aluguel.iniciadoEm, fim);
  const estourou = !pedido && passouDoBloco(aluguel.itens, aluguel.iniciadoEm, agora).length > 0;
  const temLocal = aluguel.latitude != null;
  const nome = nomeDoAluguel(aluguel);
  const falta = aReceber(aluguel);
  const noFim = falta && aluguel.pagarNoFim && aluguel.status === 'ativo';
  const selo = noFim ? 'Paga no fim' : 'A receber';

  return (
    <Pressable
      onPress={onPress}
      style={({ pressed }) => [styles.ficha, pressed && { transform: [{ scale: 0.985 }] }]}
      accessibilityRole="button"
      accessibilityLabel={`${pedido ? 'Cliente pediu para encerrar. ' : ''}${nome}, desde ${horario(aluguel.iniciadoEm, agora)}, ${tempo}, ${reais(valor)}${pedido ? '' : ' até agora'}. ${resumoItens(aluguel)}${falta ? `. ${selo}` : ''}`}
      accessibilityHint="Abrir para encerrar ou cancelar"
    >
      <Toldo faixa={22} altura={10} />
      {pedido && (
        <View style={styles.pedido}>
          <MaterialCommunityIcons name="hand-wave" size={20} color={colors.papel} />
          <Text style={styles.pedidoTexto} numberOfLines={1}>
            Cliente pediu para encerrar · há {duracao(agora - new Date(pedido).getTime())}
          </Text>
        </View>
      )}
      <View style={styles.corpo}>
        <View style={styles.topo}>
          <Text style={styles.nome} numberOfLines={aluguel.clienteNome ? 1 : 2}>
            {nome}
          </Text>
          <Text style={styles.desde}>desde {horario(aluguel.iniciadoEm, agora)}</Text>
        </View>

        <View style={styles.numeros}>
          <View>
            <Text style={styles.numero}>{tempo}</Text>
            <Text style={styles.legenda}>{pedido ? `parou às ${horario(pedido, agora)}` : 'na rua'}</Text>
          </View>
          <View style={{ alignItems: 'flex-end' }}>
            <Text style={[styles.numero, estourou && { color: colors.sinal }]}>{reais(valor)}</Text>
            <Text style={[styles.legenda, estourou && styles.legendaAlerta]}>
              {pedido ? 'a cobrar' : estourou ? 'passou do período' : 'até agora'}
            </Text>
          </View>
        </View>
      </View>

      {/* picote do canhoto */}
      <View style={styles.picote}>
        <View style={[styles.furo, { left: -9 }]} />
        <View style={styles.tracejado} />
        <View style={[styles.furo, { right: -9 }]} />
      </View>

      <View style={styles.pe}>
        {/* Sem nome, os itens já são o título. */}
        {aluguel.clienteNome && (
          <Text style={styles.itens} numberOfLines={2}>
            {resumoItens(aluguel)}
          </Text>
        )}
        <View style={styles.local}>
          {localizacao && (
            <>
              <MaterialCommunityIcons
                name={temLocal ? 'map-marker-check' : 'map-marker-question-outline'}
                size={18}
                color={temLocal ? colors.pago : colors.tintaSuave}
              />
              <Text style={[styles.localTexto, temLocal && { color: colors.pago }]}>
                {temLocal ? 'Localização recebida' : 'Cliente ainda não enviou a localização'}
              </Text>
            </>
          )}
          {falta && <Text style={noFim ? styles.seloNoFim : styles.seloAReceber}>{selo}</Text>}
        </View>
      </View>
    </Pressable>
  );
}

const styles = StyleSheet.create({
  ficha: {
    backgroundColor: colors.papel,
    borderRadius: 16,
    overflow: 'hidden',
    marginBottom: space.md,
    borderWidth: 1.5,
    borderColor: colors.linha,
  },
  pedido: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: space.sm,
    backgroundColor: colors.sinal,
    paddingHorizontal: space.md,
    paddingVertical: space.sm,
    marginBottom: space.xs,
  },
  pedidoTexto: { flex: 1, fontFamily: fonts.textoForte, fontSize: size.corpo, color: colors.papel },
  corpo: { paddingHorizontal: space.md, paddingTop: 2 },
  topo: { flexDirection: 'row', alignItems: 'baseline', justifyContent: 'space-between', gap: space.sm },
  nome: { flex: 1, fontFamily: fonts.titulo, fontSize: size.destaque + 2, color: colors.tinta },
  desde: { fontFamily: fonts.textoMedio, fontSize: size.pequeno, color: colors.tintaSuave },
  numeros: { flexDirection: 'row', justifyContent: 'space-between', alignItems: 'flex-end', marginTop: 2 },
  numero: {
    fontFamily: fonts.numero,
    fontSize: size.grande,
    lineHeight: 48,
    color: colors.tinta,
    fontVariant: ['tabular-nums'],
  },
  legenda: { fontFamily: fonts.textoMedio, fontSize: size.pequeno, color: colors.tintaSuave, marginTop: -2 },
  legendaAlerta: { color: colors.sinal, fontFamily: fonts.textoForte },
  picote: { height: 18, justifyContent: 'center', marginTop: space.sm },
  furo: {
    position: 'absolute',
    width: 18,
    height: 18,
    borderRadius: 9,
    backgroundColor: colors.areia,
    borderWidth: 1.5,
    borderColor: colors.linha,
  },
  tracejado: {
    marginHorizontal: 16,
    borderTopWidth: 1.5,
    borderStyle: 'dashed',
    borderColor: colors.linha,
  },
  pe: { paddingHorizontal: space.md, paddingBottom: 14, gap: 6 },
  itens: { fontFamily: fonts.textoForte, fontSize: size.corpo, color: colors.tinta, lineHeight: 22 },
  local: { flexDirection: 'row', alignItems: 'center', gap: 6 },
  seloAReceber: { marginLeft: 'auto', fontFamily: fonts.textoForte, fontSize: size.pequeno, color: colors.sinal },
  seloNoFim: { marginLeft: 'auto', fontFamily: fonts.textoForte, fontSize: size.pequeno, color: colors.tintaSuave },
  localTexto: { flexShrink: 1, fontFamily: fonts.textoMedio, fontSize: size.pequeno, color: colors.tintaSuave },
});
