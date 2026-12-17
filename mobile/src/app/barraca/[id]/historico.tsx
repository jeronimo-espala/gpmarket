import { useCallback, useState } from 'react';
import { Pressable, RefreshControl, SectionList, StyleSheet, Text, View } from 'react-native';
import { useFocusEffect, useRouter } from 'expo-router';
import { Aluguel, alugueisApi } from '../../../api/alugueis';
import { mensagemDe } from '../../../api/http';
import { Aviso } from '../../../components/Aviso';
import { nomeDoAluguel, resumoItens } from '../../../features/aluguel/FichaAluguel';
import { useBarraca } from '../../../features/barraca/BarracaContext';
import { reais } from '../../../lib/formato';
import { aReceber, nomeForma, situacaoPagamento } from '../../../lib/pagamento';
import { SeloPagamento } from '../../../components/SeloPagamento';
import { duracao } from '../../../lib/tempo';
import { colors, fonts, size, space, toque } from '../../../theme';
import { usePuxarParaAtualizar } from '../../../lib/usePuxarParaAtualizar';

type Dia = { titulo: string; total: number; data: Aluguel[] };

const hm = (iso: string) => new Date(iso).toLocaleTimeString('pt-BR', { hour: '2-digit', minute: '2-digit' });

function nomeDoDia(d: Date): string {
  const hoje = new Date();
  const ontem = new Date(hoje);
  ontem.setDate(hoje.getDate() - 1);
  if (d.toDateString() === hoje.toDateString()) return 'Hoje';
  if (d.toDateString() === ontem.toDateString()) return 'Ontem';
  const texto = d.toLocaleDateString('pt-BR', { weekday: 'long', day: '2-digit', month: '2-digit' });
  return texto.charAt(0).toUpperCase() + texto.slice(1);
}

/** Agrupa por dia de encerramento, do mais recente para o mais antigo, com o total recebido no dia. */
function agruparPorDia(alugueis: Aluguel[]): Dia[] {
  const dias = new Map<string, Dia>();
  for (const a of [...alugueis].sort((x, y) => y.finalizadoEm!.localeCompare(x.finalizadoEm!))) {
    const d = new Date(a.finalizadoEm!);
    const chave = d.toDateString();
    if (!dias.has(chave)) dias.set(chave, { titulo: nomeDoDia(d), total: 0, data: [] });
    const dia = dias.get(chave)!;
    dia.data.push(a);
    if (a.status === 'finalizado') dia.total += a.valorTotal ?? 0;
  }
  return [...dias.values()];
}

/** Aluguéis encerrados e cancelados, dia a dia: o caixa da barraca. */
export default function Historico() {
  const barraca = useBarraca();
  const router = useRouter();
  const [dias, setDias] = useState<Dia[] | null>(null);
  const [erro, setErro] = useState<string | null>(null);

  const carregar = useCallback(async () => {
    setErro(null);
    try {
      const [finalizados, cancelados] = await Promise.all([
        alugueisApi.listar(barraca.id, 'finalizado'),
        alugueisApi.listar(barraca.id, 'cancelado'),
      ]);
      setDias(agruparPorDia([...finalizados, ...cancelados]));
    } catch (e) {
      setErro(mensagemDe(e));
    }
  }, [barraca.id]);

  useFocusEffect(
    useCallback(() => {
      carregar();
    }, [carregar]),
  );
  const { puxando, aoPuxar } = usePuxarParaAtualizar(carregar);

  return (
    <SectionList
      sections={dias ?? []}
      keyExtractor={(a) => a.id}
      contentContainerStyle={styles.lista}
      stickySectionHeadersEnabled={false}
      refreshControl={<RefreshControl refreshing={puxando} onRefresh={aoPuxar} colors={[colors.tinta]} />}
      ListHeaderComponent={erro ? <Aviso texto={erro} /> : undefined}
      ListEmptyComponent={
        dias ? (
          <View style={styles.vazio}>
            <Text style={styles.vazioTitulo}>Nenhum aluguel encerrado</Text>
            <Text style={styles.vazioTexto}>
              Quando você encerrar ou cancelar um aluguel, ele fica guardado aqui, com o total de cada dia.
            </Text>
          </View>
        ) : undefined
      }
      renderSectionHeader={({ section }) => (
        <View style={styles.dia}>
          <Text style={styles.diaNome}>{section.titulo}</Text>
          <Text style={styles.diaTotal}>{reais(section.total)}</Text>
        </View>
      )}
      renderItem={({ item, index, section }) => {
        const cancelado = item.status === 'cancelado';
        const falta = aReceber(item);
        const forma = !cancelado && item.formaPagamento ? nomeForma(item.formaPagamento) : null;
        const tempo = duracao(new Date(item.finalizadoEm!).getTime() - new Date(item.iniciadoEm).getTime());
        return (
          <Pressable
            onPress={() => router.push({ pathname: '/aluguel/[id]', params: { id: item.id } })}
            android_ripple={{ color: 'rgba(14,42,71,0.08)' }}
            style={[
              styles.linha,
              index > 0 && styles.linhaSeparada,
              index === 0 && styles.primeira,
              index === section.data.length - 1 && styles.ultima,
            ]}
            accessibilityRole="button"
            accessibilityLabel={`${nomeDoAluguel(item)}, ${hm(item.iniciadoEm)} às ${hm(item.finalizadoEm!)}, ${cancelado ? 'cancelado' : reais(item.valorTotal ?? 0)}${falta ? ', a receber' : `, pago${forma ? ` ${forma}` : ''}`}`}
          >
            <View style={{ flex: 1 }}>
              <Text style={styles.horas}>
                {hm(item.iniciadoEm)} às {hm(item.finalizadoEm!)}
                <Text style={styles.tempo}> ({tempo})</Text>
              </Text>
              <Text style={styles.itens} numberOfLines={1}>
                {item.clienteNome ? `${item.clienteNome}: ` : ''}
                {resumoItens(item)}
              </Text>
            </View>
            {cancelado ? (
              <Text style={styles.cancelado}>Cancelado</Text>
            ) : (
              <View style={{ alignItems: 'flex-end' }}>
                <Text style={styles.valor}>{reais(item.valorTotal ?? 0)}</Text>
                <View style={styles.situacao}>
                  {!falta && forma && <Text style={styles.forma}>{forma}</Text>}
                  <SeloPagamento situacao={situacaoPagamento(item)!} />
                </View>
              </View>
            )}
          </Pressable>
        );
      }}
    />
  );
}

const styles = StyleSheet.create({
  lista: { paddingHorizontal: space.md, paddingBottom: space.lg },
  dia: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'baseline',
    marginTop: space.md,
    marginBottom: space.sm,
    paddingHorizontal: space.xs,
  },
  diaNome: { fontFamily: fonts.titulo, fontSize: size.destaque + 2, color: colors.tinta },
  diaTotal: { fontFamily: fonts.numero, fontSize: 26, color: colors.pago },
  linha: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: space.md,
    minHeight: toque.principal,
    paddingVertical: 10,
    paddingHorizontal: space.md,
    backgroundColor: colors.papel,
  },
  primeira: { borderTopLeftRadius: 14, borderTopRightRadius: 14 },
  ultima: { borderBottomLeftRadius: 14, borderBottomRightRadius: 14 },
  linhaSeparada: { borderTopWidth: 1, borderTopColor: colors.linha },
  horas: { fontFamily: fonts.textoForte, fontSize: size.corpo, color: colors.tinta },
  tempo: { fontFamily: fonts.texto, color: colors.tintaSuave },
  itens: { fontFamily: fonts.texto, fontSize: size.pequeno + 1, color: colors.tintaSuave, marginTop: 2 },
  valor: { fontFamily: fonts.numero, fontSize: 26, color: colors.tinta, fontVariant: ['tabular-nums'] },
  cancelado: {
    fontFamily: fonts.textoForte,
    fontSize: size.pequeno,
    color: colors.sinal,
  },
  situacao: { flexDirection: 'row', alignItems: 'center', gap: 6, marginTop: 2 },
  forma: { fontFamily: fonts.textoMedio, fontSize: size.pequeno, color: colors.tintaSuave },
  vazio: { paddingTop: space.lg, paddingHorizontal: space.xs, maxWidth: 360 },
  vazioTitulo: { fontFamily: fonts.titulo, fontSize: size.titulo, color: colors.tinta, marginBottom: space.sm },
  vazioTexto: { fontFamily: fonts.texto, fontSize: size.corpo + 1, lineHeight: 25, color: colors.tinta },
});
