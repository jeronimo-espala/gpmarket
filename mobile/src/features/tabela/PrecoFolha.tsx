import { useEffect, useState } from 'react';
import { Alert, StyleSheet, Text, View } from 'react-native';
import * as Haptics from 'expo-haptics';
import { mensagemDe } from '../../api/http';
import { Item, Modalidade, Preco, itensApi } from '../../api/itens';
import { Aviso } from '../../components/Aviso';
import { Botao } from '../../components/Botao';
import { Campo } from '../../components/Campo';
import { Contador } from '../../components/Contador';
import { Escolha } from '../../components/Escolha';
import { Folha } from '../../components/Folha';
import { Interruptor } from '../../components/Interruptor';
import { lerValor, nomeModalidade, valorParaCampo } from '../../lib/formato';
import { colors, fonts, size } from '../../theme';

/** undefined = fechado; { item } = novo preço do item; { item, preco } = edição. */
export type AlvoPreco = { item: Item; preco?: Preco } | undefined;

type Props = { alvo: AlvoPreco; onFechar: () => void; onSalvo: () => void };

const explicacao: Record<Modalidade, string> = {
  hora: 'Cobra por hora iniciada: 2h10 de uso conta 3 horas.',
  diaria: 'Cobra por dia: cada 24h iniciadas conta uma diária.',
  periodo: 'Preço fechado por um bloco de horas, ex.: R$ 50 por 4 horas. Passou do bloco, conta outro.',
};

export function PrecoFolha({ alvo, onFechar, onSalvo }: Props) {
  const visivel = alvo !== undefined;
  const preco = alvo?.preco;
  const [modalidade, setModalidade] = useState<Modalidade>('hora');
  const [horas, setHoras] = useState(4);
  const [valor, setValor] = useState('');
  const [ativo, setAtivo] = useState(true);
  const [salvando, setSalvando] = useState(false);
  const [erro, setErro] = useState<string | null>(null);
  const [tentou, setTentou] = useState(false);

  useEffect(() => {
    if (!visivel) return;
    setModalidade(preco?.modalidade ?? 'hora');
    setHoras(preco?.duracaoHoras ?? 4);
    setValor(preco ? valorParaCampo(preco.valor) : '');
    setAtivo(preco?.ativo ?? true);
    setErro(null);
    setTentou(false);
  }, [visivel, preco]);

  const numero = lerValor(valor);
  const valorInvalido = numero === null;

  const concluir = () => {
    Haptics.performAndroidHapticsAsync(Haptics.AndroidHaptics.Confirm).catch(() => {});
    onSalvo();
  };

  const salvar = async () => {
    setTentou(true);
    if (!alvo || numero === null) return;
    setSalvando(true);
    setErro(null);
    try {
      const dados = {
        modalidade,
        duracaoHoras: modalidade === 'periodo' ? horas : null,
        valor: numero,
        ativo,
      };
      if (preco) await itensApi.atualizarPreco(preco.id, dados);
      else await itensApi.criarPreco(alvo.item.id, dados);
      concluir();
    } catch (e) {
      setErro(mensagemDe(e));
    } finally {
      setSalvando(false);
    }
  };

  const excluir = () => {
    if (!preco || !alvo) return;
    const nome = nomeModalidade(preco.modalidade, preco.duracaoHoras).toLowerCase();
    Alert.alert(
      'Excluir preço',
      `Excluir o preço por ${nome} de "${alvo.item.nome}"? Aluguéis já feitos mantêm o valor que foi cobrado.`,
      [
        { text: 'Manter', style: 'cancel' },
        {
          text: 'Excluir',
          style: 'destructive',
          onPress: async () => {
            try {
              await itensApi.excluirPreco(preco.id);
              concluir();
            } catch (e) {
              setErro(mensagemDe(e));
            }
          },
        },
      ],
    );
  };

  return (
    <Folha
      visivel={visivel}
      titulo={`${preco ? 'Editar preço' : 'Novo preço'}: ${alvo?.item.nome ?? ''}`}
      onFechar={onFechar}
      rodape={
        <>
          <Botao titulo={preco ? 'Salvar preço' : 'Adicionar preço'} onPress={salvar} carregando={salvando} />
          {preco && <Botao titulo="Excluir preço" variante="perigo" onPress={excluir} />}
        </>
      }
    >
      {erro && <Aviso texto={erro} />}

      <Text style={styles.rotulo}>Cobrar por</Text>
      <Escolha
        opcoes={[
          { valor: 'hora', rotulo: 'Hora' },
          { valor: 'diaria', rotulo: 'Diária' },
          { valor: 'periodo', rotulo: 'Período' },
        ]}
        valor={modalidade}
        onChange={setModalidade}
      />
      <Text style={styles.explicacao}>{explicacao[modalidade]}</Text>

      {modalidade === 'periodo' && (
        <View style={styles.periodo}>
          <Text style={styles.rotulo}>Duração do período</Text>
          <Contador valor={horas} onChange={setHoras} min={1} max={720} sufixo="h" rotuloAcessivel="Duração em horas" />
        </View>
      )}

      <Campo
        rotulo={modalidade === 'periodo' ? `Valor do período de ${horas}h, por unidade` : `Valor por ${modalidade === 'hora' ? 'hora' : 'dia'}, por unidade`}
        prefixo="R$"
        grande
        placeholder="0"
        value={valor}
        onChangeText={(v) => setValor(v.replace(/[^\d,.]/g, ''))}
        keyboardType="decimal-pad"
        maxLength={10}
        erro={tentou && valorInvalido}
        ajuda={tentou && valorInvalido ? 'Informe o valor, ex.: 10 ou 12,50.' : undefined}
      />
      <Interruptor
        rotulo="Oferecer este preço"
        descricao="Desligado, o preço não aparece nos novos aluguéis."
        valor={ativo}
        onChange={setAtivo}
      />
    </Folha>
  );
}

const styles = StyleSheet.create({
  rotulo: { fontFamily: fonts.textoForte, fontSize: size.pequeno, color: colors.tinta, marginBottom: 8 },
  explicacao: {
    fontFamily: fonts.texto,
    fontSize: size.pequeno + 1,
    lineHeight: 21,
    color: colors.tintaSuave,
    marginTop: -8,
    marginBottom: 18,
  },
  periodo: { marginBottom: 18 },
});
