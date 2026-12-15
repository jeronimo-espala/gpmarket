import { useState } from 'react';
import { Text, StyleSheet } from 'react-native';
import * as Haptics from 'expo-haptics';
import { mensagemDe } from '../../api/http';
import { Item, itensApi } from '../../api/itens';
import { Aviso } from '../../components/Aviso';
import { Botao } from '../../components/Botao';
import { Campo } from '../../components/Campo';
import { Escolha } from '../../components/Escolha';
import { Folha } from '../../components/Folha';
import { textoEstoqueHoje } from '../../lib/estoque';
import { colors, fonts, size, space } from '../../theme';

type Sentido = 'repor' | 'retirar';

type Props = {
  /** undefined = fechado. */
  item: Item | undefined;
  onFechar: () => void;
  onSalvo: () => void;
};

/** Reforço (ou retirada) do estoque de um item que vale só para hoje. Só o dono abre. */
export function ReposicaoFolha({ item, onFechar, onSalvo }: Props) {
  const visivel = item !== undefined;
  const [sentido, setSentido] = useState<Sentido>('repor');
  const [quantidade, setQuantidade] = useState('');
  const [salvando, setSalvando] = useState(false);
  const [erro, setErro] = useState<string | null>(null);
  const [tentou, setTentou] = useState(false);

  // Limpa ao sair, para a próxima abertura começar do zero.
  const limpar = () => {
    setSentido('repor');
    setQuantidade('');
    setErro(null);
    setTentou(false);
  };
  const fechar = () => {
    limpar();
    onFechar();
  };

  const qtd = Number(quantidade);
  const qtdInvalida = quantidade.trim() === '' || !Number.isInteger(qtd) || qtd <= 0 || qtd > 100000;
  const estoqueHoje = item ? item.quantidadeTotal + item.reposicaoHoje : 0;

  const salvar = async () => {
    if (!item || salvando) return;
    setTentou(true);
    if (qtdInvalida) return;
    setSalvando(true);
    setErro(null);
    try {
      await itensApi.repor(item.id, sentido === 'repor' ? qtd : -qtd);
      Haptics.performAndroidHapticsAsync(Haptics.AndroidHaptics.Confirm).catch(() => {});
      limpar();
      onSalvo();
    } catch (e) {
      setErro(mensagemDe(e));
    } finally {
      setSalvando(false);
    }
  };

  return (
    <Folha
      visivel={visivel}
      titulo={item ? `Repor ${item.nome}` : 'Repor'}
      onFechar={fechar}
      rodape={<Botao titulo="Salvar" onPress={salvar} carregando={salvando} />}
    >
      {erro && <Aviso texto={erro} />}
      {item && (
        <Text style={styles.estoque}>
          {textoEstoqueHoje(item.quantidadeTotal, item.reposicaoHoje) ?? `Hoje: ${estoqueHoje} (do cadastro)`}
        </Text>
      )}
      <Escolha<Sentido>
        opcoes={[
          { valor: 'repor', rotulo: 'Repor' },
          { valor: 'retirar', rotulo: 'Retirar' },
        ]}
        valor={sentido}
        onChange={setSentido}
      />
      <Campo
        rotulo={sentido === 'repor' ? 'Quantas unidades chegaram' : 'Quantas unidades saíram'}
        placeholder="0"
        value={quantidade}
        onChangeText={(v) => setQuantidade(v.replace(/\D/g, ''))}
        keyboardType="number-pad"
        maxLength={6}
        grande
        erro={tentou && qtdInvalida}
        ajuda={
          tentou && qtdInvalida ? 'Informe uma quantidade maior que zero.' : 'Vale só para hoje. Amanhã volta ao cadastro.'
        }
      />
    </Folha>
  );
}

const styles = StyleSheet.create({
  estoque: { fontFamily: fonts.textoMedio, fontSize: size.corpo, color: colors.tinta, marginBottom: space.sm },
});
