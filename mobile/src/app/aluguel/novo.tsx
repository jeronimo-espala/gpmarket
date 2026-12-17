import { useEffect, useRef, useState } from 'react';
import { ActivityIndicator, Platform, Pressable, ScrollView, StyleSheet, Text, View } from 'react-native';
import { useLocalSearchParams, useRouter } from 'expo-router';
import * as Haptics from 'expo-haptics';
import { Disponibilidade, FormaPagamento, OpcaoPreco, alugueisApi } from '../../api/alugueis';
import { mensagemDe } from '../../api/http';
import { Aviso } from '../../components/Aviso';
import { Botao } from '../../components/Botao';
import { Campo } from '../../components/Campo';
import { Contador } from '../../components/Contador';
import { Escolha as EscolhaBotoes } from '../../components/Escolha';
import { barracasApi } from '../../api/barracas';
import { Tela } from '../../components/Tela';
import { lerValor, nomeModalidade, reais, valorParaCampo } from '../../lib/formato';
import { FORMAS, valorPrimeiroBloco } from '../../lib/pagamento';
import { lerUltimaForma, salvarUltimaForma } from '../../lib/formaLembrada';
import { celularCompleto } from '../../lib/celular';
import { ModoPraia, destinoDepoisDeCriar, modoDe } from '../../lib/modoPraia';
import { deixarAviso } from '../../lib/avisoPendente';
import { nomeDoAluguel } from '../../lib/nomeAluguel';
import { textoLivres } from '../../lib/estoque';
import { colors, fonts, raio, size, space, toque } from '../../theme';

/** O que foi escolhido de um item: a opção de preço, quantas unidades e, se mudou, o valor combinado. */
type Escolha = { preco: OpcaoPreco; quantidade: number; valor: string | null };

const ordem = { hora: 0, periodo: 1, diaria: 2 };

/** Escolher o que o cliente leva. O tempo começa a contar quando o aluguel é criado. */
export default function NovoAluguel() {
  const { barracaId } = useLocalSearchParams<{ barracaId: string }>();
  const router = useRouter();
  const [itens, setItens] = useState<Disponibilidade[] | null>(null);
  const [escolhas, setEscolhas] = useState<Record<string, Escolha>>({});
  const [modo, setModo] = useState<ModoPraia | null>(null);
  const [cliente, setCliente] = useState('');
  const [telefone, setTelefone] = useState('');
  const [erro, setErro] = useState<string | null>(null);
  const [salvando, setSalvando] = useState(false);
  const [tentou, setTentou] = useState(false);
  const [quando, setQuando] = useState<'agora' | 'fim'>('agora');
  const [forma, setFormaEstado] = useState<FormaPagamento>('pix');
  // Se o dono já tocou numa forma, a lembrada (que chega depois) não passa por cima.
  const escolheuForma = useRef(false);
  const setForma = (f: FormaPagamento) => {
    escolheuForma.current = true;
    setFormaEstado(f);
  };
  useEffect(() => {
    lerUltimaForma().then((f) => f && !escolheuForma.current && setFormaEstado(f));
  }, []);
  // null: o campo acompanha o total; vira texto quando o dono edita
  const [valorAgora, setValorAgora] = useState<string | null>(null);

  const carregar = () => {
    setErro(null);
    alugueisApi
      .disponibilidade(barracaId)
      .then((lista) => setItens(lista.filter((i) => i.precos.length > 0)))
      .catch((e) => setErro(mensagemDe(e)));
  };
  useEffect(carregar, [barracaId]);
  useEffect(() => {
    // Se falhar, vale como lotada: não trava a criação do aluguel.
    barracasApi
      .obter(barracaId)
      .then((b) => setModo(modoDe(b.modo)))
      .catch(() => setModo('lotada'));
  }, [barracaId]);
  const tranquila = modo === 'tranquila';
  const faltaDdd = tranquila && telefone.trim() !== '' && !celularCompleto(telefone);

  const escolher = (item: Disponibilidade, preco: OpcaoPreco) => {
    Haptics.performAndroidHapticsAsync(Haptics.AndroidHaptics.Segment_Tick).catch(() => {});
    setEscolhas((atual) => {
      const antes = atual[item.barracaItemId];
      const copia = { ...atual };
      // tocar de novo na opção marcada tira o item do aluguel
      if (antes?.preco.id === preco.id) delete copia[item.barracaItemId];
      else copia[item.barracaItemId] = { preco, quantidade: antes?.quantidade ?? 1, valor: null };
      return copia;
    });
  };

  const mudar = (itemId: string, parte: Partial<Escolha>) =>
    setEscolhas((atual) => ({ ...atual, [itemId]: { ...atual[itemId], ...parte } }));

  const linhas = Object.entries(escolhas);
  const valorDe = (e: Escolha) => (e.valor === null ? e.preco.valor : lerValor(e.valor));
  const valorInvalido = linhas.some(([, e]) => valorDe(e) === null);
  const total = valorPrimeiroBloco(linhas.map(([, e]) => ({ valor: valorDe(e) ?? 0, quantidade: e.quantidade })));
  const agora = quando === 'agora';
  const textoAgora = valorAgora ?? valorParaCampo(total);
  const pago = lerValor(textoAgora);
  const pagoInvalido = agora && (pago === null || pago <= 0);

  const alugar = async () => {
    setTentou(true);
    if (!linhas.length || valorInvalido || pagoInvalido || faltaDdd) return;
    setSalvando(true);
    setErro(null);
    try {
      const novo = await alugueisApi.criar(barracaId, {
        // Na correria da praia ninguém digita: o aluguel vira "Cliente #07". O celular, se
        // o dono quiser mandar o Pix pelo WhatsApp, entra na tela do Pix.
        clienteNome: tranquila ? cliente.trim() || null : null,
        clienteTelefone: tranquila ? telefone.trim() || null : null,
        itens: linhas.map(([, e]) => ({
          precoId: e.preco.id,
          quantidade: e.quantidade,
          valorUnitario: e.valor === null ? null : valorDe(e),
        })),
        pagarNoFim: !agora,
        formaPagamento: agora ? forma : null,
        valorPago: agora ? pago : null,
        recebido: agora && forma !== 'pix',
      });
      if (Platform.OS === 'android') Haptics.performAndroidHapticsAsync(Haptics.AndroidHaptics.Confirm).catch(() => {});
      else Haptics.notificationAsync(Haptics.NotificationFeedbackType.Success).catch(() => {});
      if (agora) salvarUltimaForma(forma);
      const destino = destinoDepoisDeCriar(modoDe(novo.modo), agora, forma);
      if (destino === 'pix') {
        // Uma etapa só: o QR do Pix, com o "Recebi" e o envio pelo WhatsApp.
        router.replace({ pathname: '/aluguel/[id]/pix', params: { id: novo.id, receber: '1' } });
      } else if (destino === 'qr') {
        const receber = agora && forma === 'pix';
        router.replace(
          receber
            ? { pathname: '/aluguel/[id]/qr', params: { id: novo.id, receber: '1' } }
            : { pathname: '/aluguel/[id]/qr', params: { id: novo.id } },
        );
      } else {
        // Sem QR: a barraca mostra o número para o dono falar ao cliente.
        deixarAviso(`${nomeDoAluguel(novo)} criado`);
        router.back();
      }
    } catch (e) {
      setErro(mensagemDe(e));
    } finally {
      setSalvando(false);
    }
  };

  const tituloBotao = !agora
    ? 'Começar aluguel'
    : forma === 'pix'
      ? 'Começar e cobrar no Pix'
      : `Recebi ${pago !== null ? reais(pago) : 'R$ 0,00'} · Começar`;

  return (
    <Tela
      titulo="Novo aluguel"
      onVoltar={() => router.back()}
      rodape={
        itens?.length ? (
          <>
            {tentou && !linhas.length && <Text style={styles.faltou}>Escolha pelo menos um item.</Text>}
            <Botao
              titulo={tituloBotao}
              onPress={alugar}
              carregando={salvando}
              desabilitado={modo === null}
              extra={linhas.length ? <Text style={styles.total}>{reais(total)}</Text> : undefined}
            />
          </>
        ) : undefined
      }
    >
      <ScrollView contentContainerStyle={styles.conteudo} keyboardShouldPersistTaps="handled">
        {erro && (
          <>
            <Aviso texto={erro} />
            {!itens && <Botao titulo="Tentar de novo" variante="contorno" onPress={carregar} />}
          </>
        )}
        {!itens && !erro && <ActivityIndicator size="large" color={colors.tinta} style={{ marginTop: space.xl }} />}

        {itens?.length === 0 && (
          <View>
            <Text style={styles.vazioTitulo}>Nada para alugar ainda</Text>
            <Text style={styles.vazioTexto}>
              Cadastre os itens e os preços na aba Tabela. Só aparecem aqui os itens ativos com pelo menos um preço.
            </Text>
          </View>
        )}

        {itens?.map((item) => (
          <CartaoItem
            key={item.barracaItemId}
            item={item}
            escolha={escolhas[item.barracaItemId]}
            onEscolher={(p) => escolher(item, p)}
            onMudar={(parte) => mudar(item.barracaItemId, parte)}
            mostrarErro={tentou}
          />
        ))}

        {!!itens?.length && tranquila && (
          <View style={styles.cliente}>
            <Text style={styles.secao}>Cliente</Text>
            <Text style={styles.secaoAjuda}>Opcional. O nome aparece na ficha e o celular serve para o WhatsApp.</Text>
            <Campo rotulo="Nome" placeholder="Ex.: João, guarda-sol azul" value={cliente} onChangeText={setCliente} maxLength={120} />
            <Campo
              rotulo="Celular"
              placeholder="(21) 99999-0000"
              value={telefone}
              onChangeText={setTelefone}
              keyboardType="phone-pad"
              maxLength={20}
              erro={tentou && faltaDdd}
              ajuda={tentou && faltaDdd ? 'Coloque o DDD, ex.: (21) 99999-0000.' : undefined}
            />
          </View>
        )}

        {!!itens?.length && (
          <View style={styles.cliente}>
            <Text style={styles.secao}>Pagamento</Text>
            <Text style={styles.secaoAjuda}>O app só marca como pago quando você confirmar que recebeu.</Text>
            <EscolhaBotoes
              opcoes={[
                { valor: 'agora', rotulo: 'Agora' },
                { valor: 'fim', rotulo: 'No fim' },
              ]}
              valor={quando}
              onChange={setQuando}
            />
            {agora && (
              <>
                <EscolhaBotoes opcoes={FORMAS} valor={forma} onChange={setForma} />
                <Campo
                  rotulo="Valor cobrado agora"
                  prefixo="R$"
                  value={textoAgora}
                  onChangeText={(v) => setValorAgora(v.replace(/[^\d,.]/g, ''))}
                  keyboardType="decimal-pad"
                  maxLength={10}
                  erro={tentou && pagoInvalido}
                  ajuda={tentou && pagoInvalido ? 'Informe o valor, ex.: 15 ou 12,50.' : undefined}
                />
              </>
            )}
          </View>
        )}
      </ScrollView>
    </Tela>
  );
}

type CartaoProps = {
  item: Disponibilidade;
  escolha?: Escolha;
  onEscolher: (p: OpcaoPreco) => void;
  onMudar: (parte: Partial<Escolha>) => void;
  mostrarErro: boolean;
};

function CartaoItem({ item, escolha, onEscolher, onMudar, mostrarErro }: CartaoProps) {
  const precos = [...item.precos].sort(
    (a, b) => ordem[a.modalidade] - ordem[b.modalidade] || (a.duracaoHoras ?? 0) - (b.duracaoHoras ?? 0),
  );
  const livres = item.quantidadeDisponivel;
  const passou = escolha && escolha.quantidade > livres;
  const valorErrado = escolha && escolha.valor !== null && lerValor(escolha.valor) === null;

  return (
    <View style={[styles.cartao, escolha && styles.cartaoMarcado]}>
      <View style={styles.cabeca}>
        <Text style={styles.nome} numberOfLines={2}>
          {item.nome}
        </Text>
        <Text style={[styles.livres, livres <= 0 && { color: colors.sinal }]}>
          {textoLivres(item)}
        </Text>
      </View>

      <View style={styles.opcoes} accessibilityRole="radiogroup">
        {precos.map((p) => {
          const marcado = escolha?.preco.id === p.id;
          return (
            <Pressable
              key={p.id}
              onPress={() => onEscolher(p)}
              style={[styles.opcao, marcado && styles.opcaoMarcada]}
              accessibilityRole="radio"
              accessibilityState={{ selected: marcado }}
              accessibilityLabel={`${nomeModalidade(p.modalidade, p.duracaoHoras)}, ${reais(p.valor)}`}
            >
              <Text style={[styles.opcaoNome, marcado && styles.opcaoTextoMarcado]}>
                {nomeModalidade(p.modalidade, p.duracaoHoras)}
              </Text>
              <Text style={[styles.opcaoValor, marcado && styles.opcaoTextoMarcado]}>{reais(p.valor)}</Text>
            </Pressable>
          );
        })}
      </View>

      {escolha && (
        <View style={styles.detalhe}>
          <View style={styles.qtdLinha}>
            <Text style={styles.qtdRotulo}>Quantidade</Text>
            <Contador
              valor={escolha.quantidade}
              onChange={(quantidade) => onMudar({ quantidade })}
              min={1}
              max={1000}
              rotuloAcessivel={`Quantidade de ${item.nome}`}
            />
          </View>
          {passou && (
            <Aviso
              tipo="info"
              texto={
                livres <= 0
                  ? 'Pela contagem, nenhum está livre. Se tiver um na mão, pode alugar mesmo assim.'
                  : `Pela contagem, só ${livres} ${livres === 1 ? 'está livre' : 'estão livres'}. Pode alugar mesmo assim.`
              }
            />
          )}

          {escolha.valor === null ? (
            <Pressable
              onPress={() => onMudar({ valor: valorParaCampo(escolha.preco.valor) })}
              style={styles.combinar}
              accessibilityRole="button"
            >
              <Text style={styles.combinarTexto}>
                {reais(escolha.preco.valor)} cada. <Text style={styles.combinarLink}>Combinou outro valor?</Text>
              </Text>
            </Pressable>
          ) : (
            <Campo
              rotulo={`Valor combinado por ${nomeModalidade(escolha.preco.modalidade, escolha.preco.duracaoHoras).toLowerCase()}, cada`}
              prefixo="R$"
              value={escolha.valor}
              onChangeText={(v) => onMudar({ valor: v.replace(/[^\d,.]/g, '') })}
              keyboardType="decimal-pad"
              maxLength={10}
              autoFocus
              erro={mostrarErro && !!valorErrado}
              ajuda={
                mostrarErro && valorErrado
                  ? 'Informe o valor, ex.: 15 ou 12,50.'
                  : `Na tabela: ${reais(escolha.preco.valor)}. Apague para voltar ao da tabela.`
              }
              onBlur={() => escolha.valor?.trim() === '' && onMudar({ valor: null })}
            />
          )}
        </View>
      )}
    </View>
  );
}

const styles = StyleSheet.create({
  conteudo: { paddingHorizontal: space.md, paddingBottom: space.xl },
  cartao: {
    backgroundColor: colors.papel,
    borderRadius: 16,
    borderWidth: 1.5,
    borderColor: colors.linha,
    padding: space.md,
    marginBottom: 12,
  },
  cartaoMarcado: { borderColor: colors.tinta, borderWidth: 2 },
  cabeca: { flexDirection: 'row', alignItems: 'baseline', justifyContent: 'space-between', gap: space.sm },
  nome: { flex: 1, fontFamily: fonts.numero, fontSize: 26, lineHeight: 30, color: colors.tinta },
  livres: { fontFamily: fonts.textoForte, fontSize: size.pequeno, color: colors.tintaSuave },
  opcoes: { flexDirection: 'row', flexWrap: 'wrap', gap: space.sm, marginTop: 12 },
  opcao: {
    minHeight: toque.secundario,
    minWidth: 96,
    flexGrow: 1,
    paddingHorizontal: 12,
    paddingVertical: 6,
    borderRadius: raio.campo,
    borderWidth: 2,
    borderColor: colors.tinta,
    justifyContent: 'center',
  },
  opcaoMarcada: { backgroundColor: colors.tinta },
  opcaoNome: { fontFamily: fonts.textoForte, fontSize: size.pequeno, color: colors.tinta },
  opcaoValor: { fontFamily: fonts.numero, fontSize: 24, lineHeight: 27, color: colors.tinta },
  opcaoTextoMarcado: { color: colors.lona },
  detalhe: { marginTop: space.md },
  qtdLinha: { flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', marginBottom: 12 },
  qtdRotulo: { fontFamily: fonts.textoForte, fontSize: size.corpo, color: colors.tinta },
  combinar: { minHeight: toque.minimo, justifyContent: 'center' },
  combinarTexto: { fontFamily: fonts.texto, fontSize: size.corpo, color: colors.tinta },
  combinarLink: { fontFamily: fonts.textoForte, textDecorationLine: 'underline' },
  cliente: { marginTop: space.md },
  secao: { fontFamily: fonts.titulo, fontSize: size.destaque + 2, color: colors.tinta },
  secaoAjuda: { fontFamily: fonts.texto, fontSize: size.pequeno + 1, color: colors.tintaSuave, marginBottom: 12 },
  vazioTitulo: { fontFamily: fonts.titulo, fontSize: size.titulo, color: colors.tinta, marginBottom: space.sm },
  vazioTexto: { fontFamily: fonts.texto, fontSize: size.corpo + 1, lineHeight: 25, color: colors.tinta },
  faltou: { fontFamily: fonts.textoForte, fontSize: size.pequeno, color: colors.sinal, textAlign: 'center' },
  total: { fontFamily: fonts.numero, fontSize: 26, color: colors.tinta },
});
