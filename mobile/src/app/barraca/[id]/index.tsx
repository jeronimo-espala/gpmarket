import { useCallback, useRef, useState } from 'react';
import { FlatList, Pressable, RefreshControl, StyleSheet, Text, View } from 'react-native';
import { Link, useFocusEffect, useRouter } from 'expo-router';
import * as Haptics from 'expo-haptics';
import { Aluguel, alugueisApi } from '../../../api/alugueis';
import { mensagemDe } from '../../../api/http';
import { Aviso } from '../../../components/Aviso';
import { barracasApi } from '../../../api/barracas';
import { Escolha } from '../../../components/Escolha';
import { ModoPraia, ROTULO_MODO, modoDe } from '../../../lib/modoPraia';
import { pegarAviso } from '../../../lib/avisoPendente';
import { Botao } from '../../../components/Botao';
import { FichaAluguel } from '../../../features/aluguel/FichaAluguel';
import { useBarraca } from '../../../features/barraca/BarracaContext';
import { reais } from '../../../lib/formato';
import { fimDaCobranca, useAgora, valorAte } from '../../../lib/tempo';
import { colors, fonts, size, space, toque } from '../../../theme';
import { usePuxarParaAtualizar } from '../../../lib/usePuxarParaAtualizar';

// Recarrega de tempos em tempos para ver a localização e os pedidos de encerramento do QR.
const RECARREGAR_MS = 3000;
const RECADO_MS = 5000;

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
  const [aReceber, setAReceber] = useState<Aluguel[]>([]);
  const [erro, setErro] = useState<string | null>(null);
  const [modo, setModo] = useState<ModoPraia>(modoDe(barraca.modo));
  const [erroModo, setErroModo] = useState<string | null>(null);
  const trocando = useRef(false);
  // Conta os toques no seletor: uma busca que começou antes de um toque não pode desfazê-lo.
  const trocas = useRef(0);
  // Pedidos já vistos, para vibrar só quando chega um novo (e não na primeira carga).
  const pedidosVistos = useRef<Set<string> | null>(null);

  const carregar = useCallback(
    async (silencioso = false) => {
      try {
        // A faixa é um extra: se esta busca falhar, a lista de ativos segue funcionando.
        const encerrados = alugueisApi.encerradosAReceber(barraca.id).catch(() => null);
        // O modo também é um extra: se falhar, fica o último conhecido.
        const trocasAoIniciar = trocas.current;
        const modoAtual = barracasApi.obter(barraca.id).then((b) => b.modo).catch(() => null);
        const lista = await alugueisApi.listar(barraca.id, 'ativo');
        const m = await modoAtual;
        if (m && !trocando.current && trocas.current === trocasAoIniciar) setModo(modoDe(m));
        const pendentes = await encerrados;
        if (pendentes) setAReceber(pendentes);
        const pedidos = new Set(lista.filter((a) => a.encerramentoSolicitadoEm).map((a) => a.id));
        if (pedidosVistos.current && [...pedidos].some((id) => !pedidosVistos.current!.has(id))) {
          Haptics.notificationAsync(Haptics.NotificationFeedbackType.Warning).catch(() => {});
        }
        pedidosVistos.current = pedidos;
        setAlugueis(ordenar(lista));
        setErro(null);
      } catch (e) {
        if (!silencioso) setErro(mensagemDe(e));
      }
    },
    [barraca.id],
  );

  // Recado do novo aluguel ("Cliente #07 criado"): aparece por alguns segundos.
  const [recado, setRecado] = useState<string | null>(null);
  useFocusEffect(
    useCallback(() => {
      const texto = pegarAviso();
      if (!texto) return;
      setRecado(texto);
      const t = setTimeout(() => setRecado(null), RECADO_MS);
      return () => clearTimeout(t);
    }, []),
  );

  useFocusEffect(
    useCallback(() => {
      carregar();
      const t = setInterval(() => carregar(true), RECARREGAR_MS);
      return () => clearInterval(t);
    }, [carregar]),
  );
  const { puxando, aoPuxar } = usePuxarParaAtualizar(carregar);

  const trocarModo = async (novo: ModoPraia) => {
    if (novo === modo || trocando.current) return;
    const antes = modo;
    trocando.current = true;
    trocas.current += 1;
    setErroModo(null);
    setModo(novo);
    try {
      await barracasApi.trocarModo(barraca.id, novo);
    } catch (e) {
      setModo(antes);
      setErroModo(mensagemDe(e));
    } finally {
      trocando.current = false;
    }
  };

  const total = alugueis?.reduce((s, a) => s + valorAte(a.itens, a.iniciadoEm, fimDaCobranca(a, agora)), 0) ?? 0;
  const somaAReceber = aReceber.reduce((s, a) => s + (a.valorTotal ?? 0), 0);
  const textoFaixa = `${aReceber.length} ${aReceber.length === 1 ? 'encerrado sem receber' : 'encerrados sem receber'} · ${reais(somaAReceber)}`;
  const vazio = alugueis?.length === 0;

  return (
    <View style={{ flex: 1 }}>
      <FlatList
        data={alugueis ?? []}
        keyExtractor={(a) => a.id}
        contentContainerStyle={styles.lista}
        refreshControl={
          <RefreshControl refreshing={puxando} onRefresh={aoPuxar} colors={[colors.tinta]} />
        }
        ListHeaderComponent={
          <>
            {erro && <Aviso texto={erro} />}
            {erroModo && <Aviso texto={erroModo} />}
            {barraca.meuPapel === 'dono' ? (
              <Escolha
                compacto
                opcoes={(['lotada', 'tranquila'] as const).map((m) => ({ valor: m, rotulo: ROTULO_MODO[m] }))}
                valor={modo}
                onChange={trocarModo}
              />
            ) : (
              <Text style={styles.modoAtual}>{ROTULO_MODO[modo]}</Text>
            )}
            <View style={{ height: space.sm }} />
            {recado && (
              <View style={styles.recado} accessibilityLiveRegion="polite" accessibilityRole="alert">
                <Text style={styles.recadoTexto}>{recado}</Text>
              </View>
            )}
            {aReceber.length > 0 && (
              <Pressable
                onPress={() => router.push({ pathname: '/aluguel/a-receber', params: { barracaId: barraca.id } })}
                android_ripple={{ color: 'rgba(255,255,255,0.2)' }}
                style={styles.faixa}
                accessibilityRole="button"
                accessibilityLabel={textoFaixa}
              >
                <Text style={styles.faixaTexto}>{textoFaixa}</Text>
              </Pressable>
            )}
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
  modoAtual: { fontFamily: fonts.textoForte, fontSize: size.pequeno, color: colors.tintaSuave, marginBottom: space.sm },
  recado: { backgroundColor: colors.pago, borderRadius: 12, paddingVertical: 12, paddingHorizontal: 16, marginBottom: space.sm },
  recadoTexto: { fontFamily: fonts.numero, fontSize: 24, color: colors.papel, textAlign: 'center' },
  lista: { paddingHorizontal: space.md, paddingTop: space.xs, paddingBottom: space.md },
  faixa: {
    minHeight: toque.principal,
    justifyContent: 'center',
    paddingHorizontal: space.md,
    marginBottom: space.sm,
    borderRadius: 14,
    backgroundColor: colors.sinal,
  },
  faixaTexto: { fontFamily: fonts.textoForte, fontSize: size.corpo, color: colors.papel },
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
