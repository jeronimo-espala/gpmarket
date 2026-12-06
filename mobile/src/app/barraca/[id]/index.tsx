import { useCallback, useRef, useState } from 'react';
import { FlatList, RefreshControl, StyleSheet, Text, View } from 'react-native';
import { Link, useFocusEffect, useRouter } from 'expo-router';
import * as Haptics from 'expo-haptics';
import { Aluguel, alugueisApi } from '../../../api/alugueis';
import { mensagemDe } from '../../../api/http';
import { Aviso } from '../../../components/Aviso';
import { Botao } from '../../../components/Botao';
import { FichaAluguel } from '../../../features/aluguel/FichaAluguel';
import { useBarraca } from '../../../features/barraca/BarracaContext';
import { reais } from '../../../lib/formato';
import { fimDaCobranca, useAgora, valorAte } from '../../../lib/tempo';
import { colors, fonts, size, space } from '../../../theme';

// Recarrega de tempos em tempos para ver a localização e os pedidos de encerramento do QR.
const RECARREGAR_MS = 3000;

/** Pedidos de encerramento primeiro (o mais antigo antes); depois os aluguéis mais antigos. */
function ordenar(lista: Aluguel[]): Aluguel[] {
  return [...lista].sort((a, b) => {
    const pa = a.encerramentoSolicitadoEm, pb = b.encerramentoSolicitadoEm;
    if (pa && pb) return pa.localeCompare(pb);
    if (pa || pb) return pa ? -1 : 1;
    return a.iniciadoEm.localeCompare(b.iniciadoEm);
  });
}

/** Aluguéis ativos: o que está na areia agora, com tempo e valor correndo. */
export default function NaRua() {
  const barraca = useBarraca();
  const router = useRouter();
  const agora = useAgora();
  const [alugueis, setAlugueis] = useState<Aluguel[] | null>(null);
  const [carregando, setCarregando] = useState(false);
  const [erro, setErro] = useState<string | null>(null);
  // Pedidos já vistos, para vibrar só quando chega um novo (e não na primeira carga).
  const pedidosVistos = useRef<Set<string> | null>(null);

  const carregar = useCallback(
    async (silencioso = false) => {
      if (!silencioso) setCarregando(true);
      try {
        const lista = await alugueisApi.listar(barraca.id, 'ativo');
        const pedidos = new Set(lista.filter((a) => a.encerramentoSolicitadoEm).map((a) => a.id));
        if (pedidosVistos.current && [...pedidos].some((id) => !pedidosVistos.current!.has(id))) {
          Haptics.notificationAsync(Haptics.NotificationFeedbackType.Warning).catch(() => {});
        }
        pedidosVistos.current = pedidos;
        setAlugueis(ordenar(lista));
        setErro(null);
      } catch (e) {
        if (!silencioso) setErro(mensagemDe(e));
      } finally {
        setCarregando(false);
      }
    },
    [barraca.id],
  );

  useFocusEffect(
    useCallback(() => {
      carregar();
      const t = setInterval(() => carregar(true), RECARREGAR_MS);
      return () => clearInterval(t);
    }, [carregar]),
  );

  const total = alugueis?.reduce((s, a) => s + valorAte(a.itens, a.iniciadoEm, fimDaCobranca(a, agora)), 0) ?? 0;
  const vazio = alugueis?.length === 0;

  return (
    <View style={{ flex: 1 }}>
      <FlatList
        data={alugueis ?? []}
        keyExtractor={(a) => a.id}
        contentContainerStyle={styles.lista}
        refreshControl={
          <RefreshControl refreshing={carregando} onRefresh={() => carregar()} colors={[colors.tinta]} />
        }
        ListHeaderComponent={
          <>
            {erro && <Aviso texto={erro} />}
            {!!alugueis?.length && (
              <View style={styles.resumo}>
                <Text style={styles.resumoTexto}>
                  {alugueis.length === 1 ? '1 aluguel na rua' : `${alugueis.length} aluguéis na rua`}
                </Text>
                <Text style={styles.resumoTexto}>{reais(total)} até agora</Text>
              </View>
            )}
          </>
        }
        renderItem={({ item }) => (
          <FichaAluguel
            aluguel={item}
            agora={agora}
            onPress={() => router.push({ pathname: '/aluguel/[id]', params: { id: item.id } })}
          />
        )}
        ListEmptyComponent={
          vazio ? (
            <View style={styles.vazio}>
              <Text style={styles.vazioTitulo}>Nada na rua agora</Text>
              <Text style={styles.vazioTexto}>
                Toque em Novo aluguel quando o cliente pegar um guarda-sol ou uma cadeira. O tempo começa a contar na
                hora.
              </Text>
              <Text style={styles.vazioTexto}>
                Os preços vêm da{' '}
                <Link href={{ pathname: '/barraca/[id]/tabela', params: { id: barraca.id } }} style={styles.link}>
                  tabela
                </Link>
                .
              </Text>
            </View>
          ) : undefined
        }
      />

      <View style={styles.rodape}>
        <Botao
          titulo="Novo aluguel"
          onPress={() => router.push({ pathname: '/aluguel/novo', params: { barracaId: barraca.id } })}
        />
      </View>
    </View>
  );
}

const styles = StyleSheet.create({
  lista: { paddingHorizontal: space.md, paddingTop: space.xs, paddingBottom: space.md },
  resumo: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    paddingHorizontal: space.xs,
    marginBottom: space.sm,
  },
  resumoTexto: { fontFamily: fonts.textoForte, fontSize: size.pequeno, color: colors.tintaSuave },
  vazio: { paddingTop: space.lg, paddingHorizontal: space.xs, maxWidth: 360 },
  vazioTitulo: { fontFamily: fonts.titulo, fontSize: size.titulo, color: colors.tinta, marginBottom: space.sm },
  vazioTexto: {
    fontFamily: fonts.texto,
    fontSize: size.corpo + 1,
    lineHeight: 25,
    color: colors.tinta,
    marginBottom: space.sm,
  },
  link: { fontFamily: fonts.textoForte, textDecorationLine: 'underline', color: colors.tinta },
  rodape: { paddingHorizontal: space.md, paddingVertical: space.sm },
});
