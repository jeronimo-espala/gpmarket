import { useEffect, useRef, useState } from 'react';
import { Alert, TextInputInstance } from 'react-native';
import * as Haptics from 'expo-haptics';
import { ApiError, mensagemDe } from '../../api/http';
import { Item, itensApi } from '../../api/itens';
import { Aviso } from '../../components/Aviso';
import { Botao } from '../../components/Botao';
import { Campo } from '../../components/Campo';
import { Folha } from '../../components/Folha';
import { Interruptor } from '../../components/Interruptor';
import { lerValor } from '../../lib/formato';
import { LinhaPreco, LinhasPreco, errosDasLinhas, novaLinha } from './LinhasPreco';

type Props = {
  barracaId: string;
  /** undefined = fechado; null = novo item; Item = edição. */
  item: Item | null | undefined;
  onFechar: () => void;
  onSalvo: () => void;
};

export function ItemFolha({ barracaId, item, onFechar, onSalvo }: Props) {
  const visivel = item !== undefined;
  const [nome, setNome] = useState('');
  const [quantidade, setQuantidade] = useState('');
  const [ativo, setAtivo] = useState(true);
  const [salvando, setSalvando] = useState(false);
  const [erro, setErro] = useState<string | null>(null);
  const [jaAlugado, setJaAlugado] = useState(false);
  const [tentou, setTentou] = useState(false);
  // Item novo: os preços vão junto. Se a gravação falhar no meio, o item já criado é reaproveitado.
  const [linhas, setLinhas] = useState<LinhaPreco[]>([]);
  const [criado, setCriado] = useState<Item | null>(null);
  const campoNome = useRef<TextInputInstance>(null);

  useEffect(() => {
    if (!visivel) return;
    setNome(item?.nome ?? '');
    setQuantidade(item ? String(item.quantidadeTotal) : '');
    setAtivo(item?.ativo ?? true);
    setErro(null);
    setJaAlugado(false);
    setTentou(false);
    setLinhas(item ? [] : [novaLinha([])]);
    setCriado(null);
  }, [visivel, item]);

  const qtd = Number(quantidade);
  const qtdInvalida = quantidade.trim() === '' || !Number.isInteger(qtd) || qtd < 0 || qtd > 100000;
  const nomeInvalido = !nome.trim();

  const concluir = () => {
    Haptics.performAndroidHapticsAsync(Haptics.AndroidHaptics.Confirm).catch(() => {});
    onSalvo();
  };

  const salvar = async (ativoFinal = ativo) => {
    setTentou(true);
    const linhasComErro = !item && Object.keys(errosDasLinhas(linhas)).length > 0;
    if (nomeInvalido || qtdInvalida || linhasComErro) return;
    setSalvando(true);
    setErro(null);
    let parcial = !!criado;
    try {
      const dados = { nome: nome.trim(), quantidadeTotal: qtd, ativo: ativoFinal };
      if (item) {
        await itensApi.atualizar(item.id, dados);
      } else {
        const novo = criado ? await itensApi.atualizar(criado.id, dados) : await itensApi.criar(barracaId, dados);
        setCriado(novo);
        parcial = true;
        for (const l of linhas) {
          if (l.salvo) continue;
          await itensApi.criarPreco(novo.id, {
            modalidade: l.modalidade,
            duracaoHoras: l.modalidade === 'periodo' ? l.horas : null,
            valor: lerValor(l.valor)!,
            ativo: true,
          });
          setLinhas((atual) => atual.map((x) => (x.chave === l.chave ? { ...x, salvo: true } : x)));
        }
      }
      concluir();
    } catch (e) {
      setErro(
        parcial
          ? `${mensagemDe(e)}\nO item já foi gravado. Toque em salvar para gravar os preços que faltam.`
          : mensagemDe(e),
      );
    } finally {
      setSalvando(false);
    }
  };

  const excluir = () => {
    if (!item) return;
    Alert.alert('Excluir item', `Excluir "${item.nome}" e todos os preços dele?`, [
      { text: 'Manter', style: 'cancel' },
      {
        text: 'Excluir',
        style: 'destructive',
        onPress: async () => {
          setErro(null);
          try {
            await itensApi.excluir(item.id);
            concluir();
          } catch (e) {
            // 409: o item tem aluguéis no histórico; a saída é desativar
            if (e instanceof ApiError && e.status === 409) setJaAlugado(true);
            else setErro(mensagemDe(e));
          }
        },
      },
    ]);
  };

  return (
    <Folha
      visivel={visivel}
      titulo={item ? 'Editar item' : 'Novo item'}
      onFechar={criado ? onSalvo : onFechar}
      focoInicial={item ? undefined : campoNome}
      rodape={
        <>
          {jaAlugado && item?.ativo ? (
            <Botao titulo="Desativar item" variante="escuro" onPress={() => salvar(false)} carregando={salvando} />
          ) : (
            <Botao titulo={item ? 'Salvar item' : 'Adicionar item'} onPress={() => salvar()} carregando={salvando} />
          )}
          {item && !jaAlugado && <Botao titulo="Excluir item" variante="perigo" onPress={excluir} />}
        </>
      }
    >
      {jaAlugado && (
        <Aviso
          tipo="info"
          texto={
            item?.ativo
              ? 'Este item já foi alugado e o histórico depende dele, então não pode ser excluído. Desative para tirá-lo dos novos aluguéis.'
              : 'Este item já foi alugado e o histórico depende dele, então não pode ser excluído. Ele já está desativado e não aparece nos novos aluguéis.'
          }
        />
      )}
      {erro && <Aviso texto={erro} />}

      <Campo
        rotulo="Nome"
        placeholder="Ex.: Guarda-sol, Cadeira de praia"
        value={nome}
        onChangeText={setNome}
        ref={campoNome}
        autoCapitalize="sentences"
        maxLength={60}
        erro={tentou && nomeInvalido}
        ajuda={tentou && nomeInvalido ? 'Dê um nome ao item.' : undefined}
      />
      <Campo
        rotulo="Quantas unidades você tem"
        placeholder="0"
        value={quantidade}
        onChangeText={(v) => setQuantidade(v.replace(/\D/g, ''))}
        keyboardType="number-pad"
        maxLength={6}
        grande
        erro={tentou && qtdInvalida}
        ajuda={
          tentou && qtdInvalida
            ? 'Informe a quantidade (pode ser 0).'
            : 'Usada para mostrar quantos ainda estão livres na hora de alugar.'
        }
      />
      {!item && <LinhasPreco linhas={linhas} onChange={setLinhas} mostrarErros={tentou} />}
      <Interruptor
        rotulo="Disponível para alugar"
        descricao="Desligado, o item some dos novos aluguéis mas continua no histórico."
        valor={ativo}
        onChange={setAtivo}
      />
    </Folha>
  );
}
