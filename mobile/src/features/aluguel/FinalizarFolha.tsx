import { useEffect, useState } from "react";
import { StyleSheet, Text, View } from "react-native";
import { Aluguel, FormaPagamento, alugueisApi } from "../../api/alugueis";
import { mensagemDe } from "../../api/http";
import { Aviso } from "../../components/Aviso";
import { Botao } from "../../components/Botao";
import { Campo } from "../../components/Campo";
import { Escolha } from "../../components/Escolha";
import { Folha } from "../../components/Folha";
import { lerValor, reais, valorParaCampo } from "../../lib/formato";
import { FORMAS, nomeForma } from "../../lib/pagamento";
import { duracao, fimDaCobranca, valorAte } from "../../lib/tempo";
import { colors, fonts, size, space } from "../../theme";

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
export function FinalizarFolha({
  aluguel,
  visivel,
  onFechar,
  onFinalizado,
}: Props) {
  const [fim, setFim] = useState(Date.now());
  const [valor, setValor] = useState("");
  const [forma, setForma] = useState<FormaPagamento>("pix");
  const [salvando, setSalvando] = useState(false);
  const [erro, setErro] = useState<string | null>(null);

  // Congela o tempo quando a folha abre: o valor não muda enquanto o dono conversa com o cliente.
  // Se o cliente pediu para encerrar pelo QR, o tempo vai só até o pedido.
  useEffect(() => {
    if (!visivel) return;
    const ate = fimDaCobranca(aluguel);
    setFim(ate);
    setValor(valorParaCampo(valorAte(aluguel.itens, aluguel.iniciadoEm, ate)));
    setForma(aluguel.formaPagamento ?? "pix");
    setErro(null);
    // só ao abrir: se a tela recarregar o aluguel, não apaga o valor que o dono digitou
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [visivel, aluguel.id]);

  const calculado = valorAte(aluguel.itens, aluguel.iniciadoEm, fim);
  const numero = lerValor(valor);
  const diferente = numero !== null && numero !== calculado;

  const jaPago = aluguel.pagoEm !== null;
  // Pagou agora e o dono ainda não confirmou: o valor é o combinado na criação, não se edita.
  const valorFixo = !jaPago && !aluguel.pagarNoFim;
  const total = valorFixo ? (aluguel.valorTotal ?? 0) : numero;
  const recebido = forma !== "pix";

  const encerrar = async () => {
    if (!jaPago && total === null) return;
    setSalvando(true);
    setErro(null);
    try {
      const dados = jaPago
        ? { valorTotal: null }
        : {
            // pago agora: o servidor mantém o valor gravado
            valorTotal: valorFixo ? null : total,
            formaPagamento: forma,
            recebido,
          };
      onFinalizado(await alugueisApi.finalizar(aluguel.id, dados));
    } catch (e) {
      setErro(mensagemDe(e));
    } finally {
      setSalvando(false);
    }
  };

  return (
    <Folha
      visivel={visivel}
      titulo={jaPago ? "Encerrar" : "Encerrar e cobrar"}
      onFechar={onFechar}
      rodape={
        <Botao
          titulo={
            jaPago
              ? "Encerrar"
              : total === null
                ? "Informe o valor"
                : recebido
                  ? `Recebi ${reais(total)}`
                  : `Cobrar ${reais(total)} no Pix`
          }
          onPress={encerrar}
          carregando={salvando}
          desabilitado={!jaPago && total === null}
        />
      }
    >
      {erro && <Aviso texto={erro} />}

      <View style={styles.conta}>
        <View>
          <Text style={styles.contaRotulo}>Tempo</Text>
          <Text style={styles.contaNumero}>
            {duracao(fim - new Date(aluguel.iniciadoEm).getTime())}
          </Text>
        </View>
        <View style={{ alignItems: "flex-end" }}>
          <Text style={styles.contaRotulo}>Pela tabela</Text>
          <Text style={styles.contaNumero}>{reais(calculado)}</Text>
        </View>
      </View>

      {jaPago ? (
        <>
          <Text style={styles.pago}>
            Já pago {reais(aluguel.valorTotal ?? 0)}
            {aluguel.formaPagamento
              ? ` ${nomeForma(aluguel.formaPagamento)}`
              : ""}
          </Text>
          {aluguel.valorTotal !== null && calculado > aluguel.valorTotal && (
            <Text style={styles.nota}>
              Pela tabela daria {reais(calculado)}.
            </Text>
          )}
        </>
      ) : (
        <>
          {valorFixo ? (
            <Text style={styles.pago}>
              Valor combinado {reais(aluguel.valorTotal ?? 0)}
            </Text>
          ) : (
            <Campo
              rotulo="Valor cobrado"
              prefixo="R$"
              grande
              value={valor}
              onChangeText={(v) => setValor(v.replace(/[^\d,.]/g, ""))}
              keyboardType="decimal-pad"
              maxLength={10}
              selectTextOnFocus
              erro={numero === null}
              ajuda={
                numero === null
                  ? "Informe o valor, ex.: 70 ou 65,50."
                  : diferente
                    ? `Valor combinado. Pela tabela seria ${reais(calculado)}.`
                    : "Se combinou outro valor com o cliente, troque aqui."
              }
            />
          )}
          <Text style={styles.rotuloForma}>Forma de pagamento</Text>
          <Escolha opcoes={FORMAS} valor={forma} onChange={setForma} />
        </>
      )}
    </Folha>
  );
}

const styles = StyleSheet.create({
  pago: {
    fontFamily: fonts.titulo,
    fontSize: size.destaque + 2,
    color: colors.tinta,
    marginBottom: space.sm,
  },
  nota: {
    fontFamily: fonts.texto,
    fontSize: size.pequeno,
    lineHeight: 20,
    color: colors.tintaSuave,
  },
  rotuloForma: {
    fontFamily: fonts.textoForte,
    fontSize: size.corpo,
    color: colors.tinta,
    marginBottom: space.sm,
  },
  conta: {
    flexDirection: "row",
    justifyContent: "space-between",
    backgroundColor: colors.tinta,
    borderRadius: 14,
    padding: space.md,
    marginBottom: space.md + 2,
  },
  contaRotulo: {
    fontFamily: fonts.textoMedio,
    fontSize: size.pequeno,
    color: "rgba(255,255,255,0.72)",
  },
  contaNumero: {
    fontFamily: fonts.numero,
    fontSize: 36,
    lineHeight: 42,
    color: colors.lona,
  },
});
