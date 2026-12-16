import { useCallback, useEffect, useState } from 'react';
import { ActivityIndicator, Alert, Linking, Pressable, ScrollView, StyleSheet, Text, View } from 'react-native';
import { useFocusEffect, useLocalSearchParams, useRouter } from 'expo-router';
import * as Haptics from 'expo-haptics';
import { MaterialCommunityIcons } from '@expo/vector-icons';
import { Aluguel, FormaPagamento, alugueisApi } from '../../../api/alugueis';
import { barracasApi } from '../../../api/barracas';
import { mensagemDe } from '../../../api/http';
import { Aviso } from '../../../components/Aviso';
import { Botao } from '../../../components/Botao';
import { Escolha } from '../../../components/Escolha';
import { Folha } from '../../../components/Folha';
import { IconeAcao, Tela } from '../../../components/Tela';
import { nomeDoAluguel } from '../../../features/aluguel/FichaAluguel';
import { FinalizarFolha } from '../../../features/aluguel/FinalizarFolha';
import { MapaAteCliente } from '../../../features/aluguel/MapaAteCliente';
import { MapaPonto } from '../../../features/barraca/MapaPonto';
import { FORMAS, aReceber, comoPagou, textoPagamento } from '../../../lib/pagamento';
import { PRECISAO_ACEITAVEL_M } from '../../../lib/geo';
import { nomeModalidade, reais } from '../../../lib/formato';
import { duracao, fimDaCobranca, horario, passouDoBloco, useAgora, valorAte } from '../../../lib/tempo';
import { abrirWhatsApp } from '../../../lib/whatsapp';
import { colors, fonts, raio, size, space } from '../../../theme';

const RECARREGAR_MS = 20000;

/** "Recebi R$ 100 em dinheiro": o dono vê o que está confirmando. */
function tituloRecebi(a: Aluguel): string {
  const valor = a.valorTotal === null ? '' : ` ${reais(a.valorTotal)}`;
  const como = a.formaPagamento ? ` ${comoPagou(a.formaPagamento)}` : '';
  return `Recebi${valor}${como}`;
}

/** Um aluguel: tempo e valor, o que o cliente levou, onde ele está. Daqui se encerra ou cancela. */
export default function DetalheAluguel() {
  const { id } = useLocalSearchParams<{ id: string }>();
  const router = useRouter();
  const agora = useAgora(10000);
  const [aluguel, setAluguel] = useState<Aluguel | null>(null);
  const [erro, setErro] = useState<string | null>(null);
  const [finalizando, setFinalizando] = useState(false);
  const [cancelando, setCancelando] = useState(false);
  const [desfazendo, setDesfazendo] = useState(false);
  const [trocando, setTrocando] = useState(false);
  const [recebendo, setRecebendo] = useState(false);
  const [escolhendoForma, setEscolhendoForma] = useState(false);
  const [salvandoForma, setSalvandoForma] = useState(false);
  const [erroForma, setErroForma] = useState<string | null>(null);
  // Se a barraca usa a localização do cliente; null enquanto não sabe (conta como não).
  const [usaLocal, setUsaLocal] = useState<boolean | null>(null);
  const barracaId = aluguel?.barracaId;

  useEffect(() => {
    if (!barracaId) return;
    let vivo = true;
    barracasApi
      .obter(barracaId)
      .then((b) => vivo && setUsaLocal(b.localizacaoCliente))
      .catch(() => {});
    return () => {
      vivo = false;
    };
  }, [barracaId]);

  const carregar = useCallback(
    () =>
      alugueisApi
        .obter(id)
        .then((a) => {
          setAluguel(a);
          setErro(null);
        })
        .catch((e) => setErro(mensagemDe(e))),
    [id],
  );

  useFocusEffect(
    useCallback(() => {
      carregar();
      const t = setInterval(carregar, RECARREGAR_MS);
      return () => clearInterval(t);
    }, [carregar]),
  );

  const cancelar = () => {
    if (!aluguel) return;
    Alert.alert('Cancelar aluguel', 'O aluguel sai da rua sem cobrança. Use quando foi aberto por engano.', [
      { text: 'Manter', style: 'cancel' },
      {
        text: 'Cancelar aluguel',
        style: 'destructive',
        onPress: async () => {
          setCancelando(true);
          try {
            await alugueisApi.cancelar(aluguel.id);
            router.back();
          } catch (e) {
            setErro(mensagemDe(e));
          } finally {
            setCancelando(false);
          }
        },
      },
    ]);
  };

  const desfazerPedido = () => {
    if (!aluguel) return;
    Alert.alert(
      'Cliente vai continuar?',
      'O pedido de encerramento sai e o tempo volta a contar desde o início do aluguel.',
      [
        { text: 'Voltar', style: 'cancel' },
        {
          text: 'Continuar aluguel',
          onPress: async () => {
            setDesfazendo(true);
            try {
              setAluguel(await alugueisApi.desfazerPedidoEncerramento(aluguel.id));
              setErro(null);
            } catch (e) {
              setErro(mensagemDe(e));
            } finally {
              setDesfazendo(false);
            }
          },
        },
      ],
    );
  };

  const finalizado = (a: Aluguel) => {
    Haptics.performAndroidHapticsAsync(Haptics.AndroidHaptics.Confirm).catch(() => {});
    setFinalizando(false);
    setAluguel(a);
    // Já pago (ou recebido em dinheiro/cartão): só volta. Pix ainda por receber abre o QR.
    if (a.pagoEm) router.back();
    else router.replace({ pathname: '/aluguel/[id]/pix', params: { id: a.id, receber: '1' } });
  };

  const abrirPixParaReceber = (a: Aluguel) =>
    router.push({ pathname: '/aluguel/[id]/pix', params: { id: a.id, receber: '1' } });

  const receber = async (a: Aluguel, forma: FormaPagamento) => {
    if (forma === 'pix') return abrirPixParaReceber(a);
    setRecebendo(true);
    try {
      setAluguel(await alugueisApi.receber(a.id, forma));
      setErro(null);
    } catch (e) {
      setErro(mensagemDe(e));
    } finally {
      setRecebendo(false);
    }
  };

  // Sem forma gravada (aluguel antigo): pergunta como foi pago antes de confirmar.
  const aoReceber = (a: Aluguel) => {
    if (a.formaPagamento) receber(a, a.formaPagamento);
    else setEscolhendoForma(true);
  };

  const trocarForma = async (forma: FormaPagamento) => {
    if (!aluguel) return;
    setSalvandoForma(true);
    setErroForma(null);
    try {
      setAluguel(await alugueisApi.trocarForma(aluguel.id, forma));
      setTrocando(false);
    } catch (e) {
      setErroForma(mensagemDe(e));
    } finally {
      setSalvandoForma(false);
    }
  };

  if (!aluguel) {
    return (
      <Tela titulo="Aluguel" onVoltar={() => router.back()}>
        <View style={{ padding: space.md }}>
          {erro ? <Aviso texto={erro} /> : <ActivityIndicator size="large" color={colors.tinta} />}
        </View>
      </Tela>
    );
  }

  const ativo = aluguel.status === 'ativo';
  // Pedido do cliente: o tempo cobrado para na hora do pedido, mesmo com o aluguel ativo.
  const pedido = ativo ? aluguel.encerramentoSolicitadoEm : null;
  const fim = fimDaCobranca(aluguel, agora);
  const tempo = duracao(fim - new Date(aluguel.iniciadoEm).getTime());
  const valorAgora = valorAte(aluguel.itens, aluguel.iniciadoEm, fim);
  const estourados = ativo && !pedido ? passouDoBloco(aluguel.itens, aluguel.iniciadoEm, agora) : [];
  const temLocal = aluguel.latitude != null && aluguel.longitude != null;

  const subtitulo = ativo
    ? `Desde ${horario(aluguel.iniciadoEm, agora)}`
    : `${horario(aluguel.iniciadoEm, agora)} até ${horario(aluguel.finalizadoEm!, agora)}`;

  return (
    <Tela
      titulo={nomeDoAluguel(aluguel)}
      subtitulo={subtitulo}
      onVoltar={() => router.back()}
      acao={
        ativo && (
          <IconeAcao
            icone="qrcode"
            rotulo="Mostrar o QR de novo"
            onPress={() => router.push({ pathname: '/aluguel/[id]/qr', params: { id: aluguel.id } })}
          />
        )
      }
      rodape={
        ativo && (
          <>
            <Botao
              titulo="Encerrar e cobrar"
              onPress={() => setFinalizando(true)}
              extra={<Text style={styles.botaoValor}>{reais(valorAgora)}</Text>}
            />
            <Botao titulo="Cancelar aluguel" variante="perigo" onPress={cancelar} carregando={cancelando} />
          </>
        )
      }
    >
      <ScrollView contentContainerStyle={styles.conteudo}>
        {erro && <Aviso texto={erro} />}

        {pedido && (
          <View style={styles.pedido} accessibilityRole="alert">
            <View style={styles.pedidoTopo}>
              <MaterialCommunityIcons name="hand-wave" size={26} color={colors.papel} />
              <View style={{ flex: 1 }}>
                <Text style={styles.pedidoTitulo}>Cliente pediu para encerrar às {horario(pedido, agora)}</Text>
                <Text style={styles.pedidoTexto}>Vá até ele cobrar ou encerre por aqui se ele vier na barraca.</Text>
              </View>
            </View>
            <Botao
              titulo="Cliente vai continuar"
              variante="contorno"
              onPress={desfazerPedido}
              carregando={desfazendo}
              style={styles.pedidoBotao}
            />
          </View>
        )}

        <View style={styles.placar}>
          <View>
            <Text style={styles.placarRotulo}>{pedido ? 'Ficou' : ativo ? 'Na rua há' : 'Ficou'}</Text>
            <Text style={styles.placarNumero}>{tempo}</Text>
          </View>
          <View style={{ alignItems: 'flex-end' }}>
            <Text style={styles.placarRotulo}>
              {pedido ? 'A cobrar' : ativo ? 'Até agora' : aluguel.status === 'finalizado' ? 'Cobrado' : 'Cancelado'}
            </Text>
            <Text style={[styles.placarNumero, aluguel.status === 'cancelado' && styles.placarMenor]}>
              {ativo
                ? reais(valorAgora)
                : aluguel.status === 'finalizado'
                  ? reais(aluguel.valorTotal ?? 0)
                  : 'sem cobrança'}
            </Text>
          </View>
        </View>
        {aluguel.status === 'finalizado' &&
          aluguel.valorTotalCalculado != null &&
          aluguel.valorTotal !== aluguel.valorTotalCalculado && (
            <Text style={styles.nota}>Valor combinado. Pela tabela seria {reais(aluguel.valorTotalCalculado)}.</Text>
          )}
        {aluguel.status !== 'cancelado' && (
          <View style={styles.pagamento}>
            <Text style={styles.pagamentoTexto}>{textoPagamento(aluguel)}</Text>
            <Pressable
              onPress={() => {
                setErroForma(null);
                setTrocando(true);
              }}
              accessibilityRole="button"
              hitSlop={8}
            >
              <Text style={styles.link}>Trocar forma</Text>
            </Pressable>
          </View>
        )}
        {aReceber(aluguel) && !(ativo && aluguel.pagarNoFim) && (
          <>
            {/* Pix de aluguel encerrado: um só caminho, o QR para cobrar. */}
            {aluguel.status === 'finalizado' && aluguel.formaPagamento === 'pix' ? (
              <Botao
                titulo="Cobrar com Pix"
                style={{ marginTop: space.sm }}
                onPress={() => abrirPixParaReceber(aluguel)}
              />
            ) : (
              <Botao
                titulo={tituloRecebi(aluguel)}
                style={{ marginTop: space.sm }}
                carregando={recebendo}
                onPress={() => aoReceber(aluguel)}
              />
            )}
          </>
        )}
        {estourados.length > 0 && (
          <Aviso
            tipo="info"
            texto={`Passou do primeiro período de ${estourados.map((i) => i.nome).join(', ')}: o valor já conta o bloco seguinte.`}
          />
        )}

        <Text style={styles.secao}>O que levou</Text>
        <View style={styles.lista}>
          {aluguel.itens.map((i, n) => (
            <View key={i.id} style={[styles.item, n > 0 && styles.itemSeparado]}>
              <Text style={styles.itemQtd}>{i.quantidade}</Text>
              <View style={{ flex: 1 }}>
                <Text style={styles.itemNome}>{i.nome}</Text>
                <Text style={styles.itemPreco}>
                  {nomeModalidade(i.modalidade, i.duracaoHoras)}, {reais(i.valorUnitario)} cada
                  {i.valorUnitario !== i.valorTabela && (
                    <Text style={styles.itemTabela}> (tabela {reais(i.valorTabela)})</Text>
                  )}
                </Text>
              </View>
            </View>
          ))}
        </View>

        {usaLocal === true && (
          <>
            <Text style={styles.secao}>Onde está</Text>
            {temLocal ? (
              <>
                {ativo ? (
                  <MapaAteCliente
                    cliente={{ latitude: aluguel.latitude!, longitude: aluguel.longitude! }}
                    precisao={aluguel.precisaoMetros}
                    estiloMapa={styles.mapa}
                  />
                ) : (
                  <View style={styles.mapa}>
                    <MapaPonto
                      ponto={{ latitude: aluguel.latitude!, longitude: aluguel.longitude! }}
                      precisao={aluguel.precisaoMetros}
                    />
                  </View>
                )}
                <Text style={styles.nota}>
                  Enviada pelo cliente às {horario(aluguel.localizacaoEm!, agora)}
                  {aluguel.precisaoMetros != null
                    ? `, precisão de cerca de ${Math.round(aluguel.precisaoMetros)} m: o cliente está em algum ponto da área amarela`
                    : ''}
                  .
                </Text>
                {aluguel.precisaoMetros != null && aluguel.precisaoMetros > PRECISAO_ACEITAVEL_M && (
                  <Text style={styles.alerta}>
                    Localização pouco precisa: o cliente pode estar longe do pino. Peça para ele enviar de novo pelo QR.
                  </Text>
                )}
                <Botao
                  titulo="Abrir no app de mapas"
                  variante="contorno"
                  onPress={() => Linking.openURL(`geo:0,0?q=${aluguel.latitude},${aluguel.longitude}(Aluguel)`)}
                />
          </>
        ) : (
          <View style={styles.semLocal}>
            <MaterialCommunityIcons name="map-marker-question-outline" size={26} color={colors.tintaSuave} />
            <Text style={styles.semLocalTexto}>
              {ativo
                ? 'O cliente ainda não enviou a localização. Mostre o QR de novo pelo ícone no alto da tela.'
                : 'O cliente não enviou a localização.'}
            </Text>
          </View>
        )}
          </>
        )}

        {aluguel.clienteTelefone && (
          <Botao
            titulo={`Ligar para ${aluguel.clienteTelefone}`}
            variante="contorno"
            style={{ marginTop: space.sm }}
            onPress={() => Linking.openURL(`tel:${aluguel.clienteTelefone!.replace(/[^\d+]/g, '')}`)}
          />
        )}
        {aluguel.clienteTelefone && (
          <Botao
            titulo="Mandar WhatsApp"
            variante="contorno"
            style={{ marginTop: space.sm }}
            onPress={() => abrirWhatsApp(aluguel.clienteTelefone!)}
          />
        )}
      </ScrollView>

      <Folha visivel={trocando} titulo="Forma de pagamento" onFechar={() => setTrocando(false)}>
        {erroForma && <Aviso texto={erroForma} />}
        <Escolha opcoes={FORMAS} valor={aluguel.formaPagamento} onChange={trocarForma} />
        {salvandoForma && <ActivityIndicator color={colors.tinta} />}
      </Folha>

      <Folha visivel={escolhendoForma} titulo="Como foi pago?" onFechar={() => setEscolhendoForma(false)}>
        <Escolha
          opcoes={FORMAS}
          valor={null}
          onChange={(forma) => {
            setEscolhendoForma(false);
            receber(aluguel, forma);
          }}
        />
      </Folha>

      {ativo && (
        <FinalizarFolha
          aluguel={aluguel}
          visivel={finalizando}
          onFechar={() => setFinalizando(false)}
          onFinalizado={finalizado}
        />
      )}
    </Tela>
  );
}

const styles = StyleSheet.create({
  conteudo: { paddingHorizontal: space.md, paddingBottom: space.xl },
  pedido: {
    backgroundColor: colors.sinal,
    borderRadius: 18,
    padding: space.md,
    marginBottom: space.sm,
    gap: space.sm,
  },
  pedidoTopo: { flexDirection: 'row', gap: space.sm, alignItems: 'flex-start' },
  pedidoTitulo: {
    fontFamily: fonts.titulo,
    fontSize: size.destaque + 2,
    color: colors.papel,
  },
  pedidoTexto: {
    fontFamily: fonts.textoMedio,
    fontSize: size.corpo,
    lineHeight: 22,
    color: colors.papel,
  },
  pedidoBotao: { backgroundColor: colors.papel },
  placar: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    backgroundColor: colors.tinta,
    borderRadius: 18,
    padding: space.md + 2,
    marginBottom: space.sm,
  },
  placarRotulo: { fontFamily: fonts.textoMedio, fontSize: size.pequeno, color: 'rgba(255,255,255,0.72)' },
  placarNumero: {
    fontFamily: fonts.numero,
    fontSize: size.grande,
    lineHeight: 50,
    color: colors.lona,
    fontVariant: ['tabular-nums'],
  },
  placarMenor: { fontSize: size.titulo, color: 'rgba(255,255,255,0.72)' },
  nota: { fontFamily: fonts.texto, fontSize: size.pequeno, lineHeight: 20, color: colors.tintaSuave, marginBottom: space.sm },
  alerta: { fontFamily: fonts.textoForte, fontSize: size.pequeno, lineHeight: 20, color: colors.sinal, marginBottom: space.sm },
  secao: {
    fontFamily: fonts.titulo,
    fontSize: size.destaque + 2,
    color: colors.tinta,
    marginTop: space.md,
    marginBottom: space.sm,
  },
  lista: {
    backgroundColor: colors.papel,
    borderRadius: raio.campo,
    borderWidth: 1.5,
    borderColor: colors.linha,
    paddingHorizontal: space.md,
  },
  item: { flexDirection: 'row', alignItems: 'center', gap: space.md, paddingVertical: 12 },
  itemSeparado: { borderTopWidth: 1, borderTopColor: colors.linha },
  itemQtd: { fontFamily: fonts.numero, fontSize: 34, color: colors.tinta, minWidth: 36, textAlign: 'center' },
  itemNome: { fontFamily: fonts.textoForte, fontSize: size.corpo + 1, color: colors.tinta },
  itemPreco: { fontFamily: fonts.texto, fontSize: size.pequeno + 1, color: colors.tintaSuave },
  itemTabela: { textDecorationLine: 'line-through' },
  mapa: {
    height: 200,
    borderRadius: raio.campo,
    overflow: 'hidden',
    borderWidth: 2,
    borderColor: colors.tinta,
    marginBottom: space.sm,
  },
  semLocal: {
    flexDirection: 'row',
    gap: space.sm,
    alignItems: 'center',
    backgroundColor: colors.papel,
    borderRadius: raio.campo,
    borderWidth: 1.5,
    borderStyle: 'dashed',
    borderColor: colors.tintaSuave,
    padding: space.md,
  },
  semLocalTexto: { flex: 1, fontFamily: fonts.texto, fontSize: size.corpo, lineHeight: 22, color: colors.tinta },
  pagamento: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
    gap: space.sm,
    marginTop: space.xs,
  },
  pagamentoTexto: { flex: 1, fontFamily: fonts.textoForte, fontSize: size.corpo, color: colors.tinta },
  link: { fontFamily: fonts.textoForte, fontSize: size.corpo, color: colors.tinta, textDecorationLine: 'underline' },
  botaoValor: { fontFamily: fonts.numero, fontSize: 26, color: colors.tinta },
});
