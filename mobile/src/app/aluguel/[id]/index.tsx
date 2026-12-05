import { useCallback, useState } from 'react';
import { ActivityIndicator, Alert, Linking, ScrollView, StyleSheet, Text, View } from 'react-native';
import { useFocusEffect, useLocalSearchParams, useRouter } from 'expo-router';
import * as Haptics from 'expo-haptics';
import { MaterialCommunityIcons } from '@expo/vector-icons';
import { Aluguel, alugueisApi } from '../../../api/alugueis';
import { mensagemDe } from '../../../api/http';
import { Aviso } from '../../../components/Aviso';
import { Botao } from '../../../components/Botao';
import { IconeAcao, Tela } from '../../../components/Tela';
import { FinalizarFolha } from '../../../features/aluguel/FinalizarFolha';
import { MapaPonto } from '../../../features/barraca/MapaPonto';
import { nomeModalidade, reais } from '../../../lib/formato';
import { duracao, horario, passouDoBloco, useAgora, valorAte } from '../../../lib/tempo';
import { colors, fonts, raio, size, space } from '../../../theme';

const RECARREGAR_MS = 20000;

/** Um aluguel: tempo e valor, o que o cliente levou, onde ele está. Daqui se encerra ou cancela. */
export default function DetalheAluguel() {
  const { id } = useLocalSearchParams<{ id: string }>();
  const router = useRouter();
  const agora = useAgora(10000);
  const [aluguel, setAluguel] = useState<Aluguel | null>(null);
  const [erro, setErro] = useState<string | null>(null);
  const [finalizando, setFinalizando] = useState(false);
  const [cancelando, setCancelando] = useState(false);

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

  const finalizado = (a: Aluguel) => {
    Haptics.performAndroidHapticsAsync(Haptics.AndroidHaptics.Confirm).catch(() => {});
    setFinalizando(false);
    setAluguel(a);
    router.back();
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
  const fim = aluguel.finalizadoEm ? new Date(aluguel.finalizadoEm).getTime() : agora;
  const tempo = duracao(fim - new Date(aluguel.iniciadoEm).getTime());
  const valorAgora = valorAte(aluguel.itens, aluguel.iniciadoEm, agora);
  const estourados = ativo ? passouDoBloco(aluguel.itens, aluguel.iniciadoEm, agora) : [];
  const temLocal = aluguel.latitude != null && aluguel.longitude != null;

  const subtitulo = ativo
    ? `Desde ${horario(aluguel.iniciadoEm, agora)}`
    : `${horario(aluguel.iniciadoEm, agora)} até ${horario(aluguel.finalizadoEm!, agora)}`;

  return (
    <Tela
      titulo={aluguel.clienteNome ?? 'Cliente sem nome'}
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

        <View style={styles.placar}>
          <View>
            <Text style={styles.placarRotulo}>{ativo ? 'Na rua há' : 'Ficou'}</Text>
            <Text style={styles.placarNumero}>{tempo}</Text>
          </View>
          <View style={{ alignItems: 'flex-end' }}>
            <Text style={styles.placarRotulo}>
              {ativo ? 'Até agora' : aluguel.status === 'finalizado' ? 'Cobrado' : 'Cancelado'}
            </Text>
            <Text style={[styles.placarNumero, aluguel.status === 'cancelado' && styles.placarMenor]}>
              {ativo ? reais(valorAgora) : aluguel.status === 'finalizado' ? reais(aluguel.valorTotal ?? 0) : 'sem cobrança'}
            </Text>
          </View>
        </View>
        {aluguel.status === 'finalizado' &&
          aluguel.valorTotalCalculado != null &&
          aluguel.valorTotal !== aluguel.valorTotalCalculado && (
            <Text style={styles.nota}>Valor combinado. Pela tabela seria {reais(aluguel.valorTotalCalculado)}.</Text>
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

        <Text style={styles.secao}>Onde está</Text>
        {temLocal ? (
          <>
            <View style={styles.mapa}>
              <MapaPonto ponto={{ latitude: aluguel.latitude!, longitude: aluguel.longitude! }} />
            </View>
            <Text style={styles.nota}>
              Enviada pelo cliente às {horario(aluguel.localizacaoEm!, agora)}
              {aluguel.precisaoMetros != null ? `, precisão de cerca de ${Math.round(aluguel.precisaoMetros)} m` : ''}.
            </Text>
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

        {aluguel.clienteTelefone && (
          <Botao
            titulo={`Ligar para ${aluguel.clienteTelefone}`}
            variante="contorno"
            style={{ marginTop: space.sm }}
            onPress={() => Linking.openURL(`tel:${aluguel.clienteTelefone!.replace(/[^\d+]/g, '')}`)}
          />
        )}
      </ScrollView>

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
  botaoValor: { fontFamily: fonts.numero, fontSize: 26, color: colors.tinta },
});
