import { useCallback, useState } from 'react';
import { FlatList, Pressable, RefreshControl, StyleSheet, Text, View } from 'react-native';
import { useFocusEffect, useLocalSearchParams, useRouter } from 'expo-router';
import { Aluguel, alugueisApi } from '../../api/alugueis';
import { mensagemDe } from '../../api/http';
import { Aviso } from '../../components/Aviso';
import { Tela } from '../../components/Tela';
import { nomeDoAluguel, resumoItens } from '../../features/aluguel/FichaAluguel';
import { reais } from '../../lib/formato';
import { nomeForma } from '../../lib/pagamento';
import { usePuxarParaAtualizar } from '../../lib/usePuxarParaAtualizar';
import { colors, fonts, size, space, toque } from '../../theme';

const hm = (iso: string) => new Date(iso).toLocaleTimeString('pt-BR', { hour: '2-digit', minute: '2-digit' });

/** Encerrados nos últimos 7 dias que o dono ainda não confirmou como recebidos. */
export default function AReceber() {
  const { barracaId } = useLocalSearchParams<{ barracaId: string }>();
  const router = useRouter();
  const [alugueis, setAlugueis] = useState<Aluguel[] | null>(null);
  const [erro, setErro] = useState<string | null>(null);

  const carregar = useCallback(async () => {
    setErro(null);
    try {
      setAlugueis(await alugueisApi.encerradosAReceber(barracaId));
    } catch (e) {
      setErro(mensagemDe(e));
    }
  }, [barracaId]);

  useFocusEffect(
    useCallback(() => {
      carregar();
    }, [carregar]),
  );
  const { puxando, aoPuxar } = usePuxarParaAtualizar(carregar);

  return (
    <Tela titulo="Sem receber" subtitulo="Encerrados nos últimos 7 dias" onVoltar={() => router.back()}>
      <FlatList
        data={alugueis ?? []}
        keyExtractor={(a) => a.id}
        contentContainerStyle={styles.lista}
        refreshControl={<RefreshControl refreshing={puxando} onRefresh={aoPuxar} colors={[colors.tinta]} />}
        ListHeaderComponent={erro ? <Aviso texto={erro} /> : undefined}
        ListEmptyComponent={
          alugueis ? (
            <View style={styles.vazio}>
              <Text style={styles.vazioTitulo}>Tudo recebido.</Text>
            </View>
          ) : undefined
        }
        renderItem={({ item, index }) => {
          const nome = nomeDoAluguel(item);
          const forma = item.formaPagamento ? nomeForma(item.formaPagamento) : null;
          return (
            <Pressable
              onPress={() => router.push({ pathname: '/aluguel/[id]', params: { id: item.id } })}
              android_ripple={{ color: 'rgba(14,42,71,0.08)' }}
              style={[styles.linha, index > 0 && styles.separada]}
              accessibilityRole="button"
              accessibilityLabel={`${nome}, encerrado às ${hm(item.finalizadoEm!)}, ${reais(item.valorTotal ?? 0)}${forma ? `, ${forma}` : ''}`}
            >
              <View style={{ flex: 1 }}>
                <Text style={styles.nome} numberOfLines={1}>{nome}</Text>
                <Text style={styles.detalhe} numberOfLines={1}>
                  Encerrado às {hm(item.finalizadoEm!)}
                  {item.numeroDoDia != null || item.clienteNome ? ` · ${resumoItens(item)}` : ''}
                </Text>
              </View>
              <View style={{ alignItems: 'flex-end' }}>
                <Text style={styles.valor}>{reais(item.valorTotal ?? 0)}</Text>
                {forma && <Text style={styles.forma}>{forma}</Text>}
              </View>
            </Pressable>
          );
        }}
      />
    </Tela>
  );
}

const styles = StyleSheet.create({
  lista: { paddingHorizontal: space.md, paddingTop: space.xs, paddingBottom: space.lg },
  linha: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: space.md,
    minHeight: toque.principal,
    paddingVertical: 10,
    paddingHorizontal: space.md,
    backgroundColor: colors.papel,
  },
  separada: { borderTopWidth: 1, borderTopColor: colors.linha },
  nome: { fontFamily: fonts.textoForte, fontSize: size.corpo, color: colors.tinta },
  detalhe: { fontFamily: fonts.texto, fontSize: size.pequeno + 1, color: colors.tintaSuave, marginTop: 2 },
  valor: { fontFamily: fonts.numero, fontSize: 26, color: colors.tinta, fontVariant: ['tabular-nums'] },
  forma: { fontFamily: fonts.textoMedio, fontSize: size.pequeno, color: colors.tintaSuave },
  vazio: { paddingTop: space.lg, paddingHorizontal: space.xs },
  vazioTitulo: { fontFamily: fonts.titulo, fontSize: size.titulo, color: colors.tinta },
});
