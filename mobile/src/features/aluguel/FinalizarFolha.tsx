import { useEffect, useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { Aluguel, alugueisApi } from '../../api/alugueis';
import { mensagemDe } from '../../api/http';
import { Aviso } from '../../components/Aviso';
import { Botao } from '../../components/Botao';
import { Campo } from '../../components/Campo';
import { Folha } from '../../components/Folha';
import { lerValor, reais, valorParaCampo } from '../../lib/formato';
import { duracao, fimDaCobranca, valorAte } from '../../lib/tempo';
import { colors, fonts, size, space } from '../../theme';

type Props = {
  aluguel: Aluguel;
  visivel: boolean;
  onFechar: () => void;
  onFinalizado: (a: Aluguel) => void;
};

/**
 * Encerrar e cobrar. Mostra o valor pela tabela e deixa cobrar outro, combinado com o cliente.
 * O valor confirmado aqui é o que fica gravado: nada de recalcular por trás.
 */
export function FinalizarFolha({ aluguel, visivel, onFechar, onFinalizado }: Props) {
  const [fim, setFim] = useState(Date.now());
  const [valor, setValor] = useState('');
  const [salvando, setSalvando] = useState(false);
  const [erro, setErro] = useState<string | null>(null);

  // Congela o tempo quando a folha abre: o valor não muda enquanto o dono conversa com o cliente.
  // Se o cliente pediu para encerrar pelo QR, o tempo vai só até o pedido.
  useEffect(() => {
    if (!visivel) return;
    const ate = fimDaCobranca(aluguel);
    setFim(ate);
    setValor(valorParaCampo(valorAte(aluguel.itens, aluguel.iniciadoEm, ate)));
    setErro(null);
    // só ao abrir: se a tela recarregar o aluguel, não apaga o valor que o dono digitou
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [visivel, aluguel.id]);

  const calculado = valorAte(aluguel.itens, aluguel.iniciadoEm, fim);
  const numero = lerValor(valor);
  const diferente = numero !== null && numero !== calculado;

  const encerrar = async () => {
    if (numero === null) return;
    setSalvando(true);
    setErro(null);
    try {
      onFinalizado(await alugueisApi.finalizar(aluguel.id, { valorTotal: numero }));
    } catch (e) {
      setErro(mensagemDe(e));
    } finally {
      setSalvando(false);
    }
  };

  return (
    <Folha
      visivel={visivel}
      titulo="Encerrar e cobrar"
      onFechar={onFechar}
      rodape={
        <Botao
          titulo={numero === null ? 'Informe o valor' : `Cobrar ${reais(numero)}`}
          onPress={encerrar}
          carregando={salvando}
          desabilitado={numero === null}
        />
      }
    >
      {erro && <Aviso texto={erro} />}

      <View style={styles.conta}>
        <View>
          <Text style={styles.contaRotulo}>Tempo</Text>
          <Text style={styles.contaNumero}>{duracao(fim - new Date(aluguel.iniciadoEm).getTime())}</Text>
        </View>
        <View style={{ alignItems: 'flex-end' }}>
          <Text style={styles.contaRotulo}>Pela tabela</Text>
          <Text style={styles.contaNumero}>{reais(calculado)}</Text>
        </View>
      </View>

      <Campo
        rotulo="Valor cobrado"
        prefixo="R$"
        grande
        value={valor}
        onChangeText={(v) => setValor(v.replace(/[^\d,.]/g, ''))}
        keyboardType="decimal-pad"
        maxLength={10}
        selectTextOnFocus
        erro={numero === null}
        ajuda={
          numero === null
            ? 'Informe o valor, ex.: 70 ou 65,50.'
            : diferente
              ? `Valor combinado. Pela tabela seria ${reais(calculado)}.`
              : 'Se combinou outro valor com o cliente, troque aqui.'
        }
      />
    </Folha>
  );
}

const styles = StyleSheet.create({
  conta: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    backgroundColor: colors.tinta,
    borderRadius: 14,
    padding: space.md,
    marginBottom: space.md + 2,
  },
  contaRotulo: { fontFamily: fonts.textoMedio, fontSize: size.pequeno, color: 'rgba(255,255,255,0.72)' },
  contaNumero: { fontFamily: fonts.numero, fontSize: 36, lineHeight: 42, color: colors.lona },
});
