import { Pressable, StyleSheet, Text, View } from 'react-native';
import { MaterialCommunityIcons } from '@expo/vector-icons';
import type { Modalidade } from '../../api/itens';
import { Campo } from '../../components/Campo';
import { Contador } from '../../components/Contador';
import { Escolha } from '../../components/Escolha';
import { lerValor, nomeModalidade } from '../../lib/formato';
import { colors, fonts, raio, size, space, toque } from '../../theme';

/** Um preço ainda não gravado, editado junto com o item novo. */
export type LinhaPreco = {
  chave: string;
  modalidade: Modalidade;
  horas: number;
  valor: string;
  /** Já foi gravado na API (numa tentativa anterior que falhou no meio). */
  salvo?: boolean;
};

let contador = 0;
const chaveNova = () => `l${++contador}`;

const assinatura = (l: Pick<LinhaPreco, 'modalidade' | 'horas'>) =>
  l.modalidade === 'periodo' ? `periodo:${l.horas}` : l.modalidade;

/** Sugere a próxima combinação que ainda não está na lista: hora, depois 4 horas, depois diária. */
export function novaLinha(existentes: LinhaPreco[]): LinhaPreco {
  const usadas = new Set(existentes.map(assinatura));
  const candidatas: Pick<LinhaPreco, 'modalidade' | 'horas'>[] = [
    { modalidade: 'hora', horas: 4 },
    { modalidade: 'periodo', horas: 4 },
    { modalidade: 'diaria', horas: 4 },
  ];
  const livre = candidatas.find((c) => !usadas.has(assinatura(c)));
  let horas = 4;
  while (!livre && usadas.has(`periodo:${horas}`)) horas++;
  return { chave: chaveNova(), valor: '', ...(livre ?? { modalidade: 'periodo', horas }) };
}

/** Erro de cada linha (pela chave): valor faltando ou combinação repetida. */
export function errosDasLinhas(linhas: LinhaPreco[]): Record<string, string> {
  const erros: Record<string, string> = {};
  const vistas = new Set<string>();
  for (const l of linhas) {
    const a = assinatura(l);
    if (vistas.has(a)) erros[l.chave] = `Já tem um preço por ${nomeModalidade(l.modalidade, l.horas).toLowerCase()} acima.`;
    else if (lerValor(l.valor) === null) erros[l.chave] = 'Informe o valor, ex.: 20 ou 12,50.';
    vistas.add(a);
  }
  return erros;
}

const rotuloValor = (l: LinhaPreco) =>
  l.modalidade === 'hora'
    ? 'Valor por hora'
    : l.modalidade === 'diaria'
      ? 'Valor da diária'
      : `Valor por ${nomeModalidade('periodo', l.horas)}`;

type Props = {
  linhas: LinhaPreco[];
  onChange: (linhas: LinhaPreco[]) => void;
  /** Mostra os erros só depois da primeira tentativa de salvar. */
  mostrarErros: boolean;
};

/** Lista editável de preços: um item pode ter vários (ex.: R$ 20 a hora, R$ 50 por 4 horas, R$ 60 a diária). */
export function LinhasPreco({ linhas, onChange, mostrarErros }: Props) {
  const erros = mostrarErros ? errosDasLinhas(linhas) : {};
  const mudar = (chave: string, parte: Partial<LinhaPreco>) =>
    onChange(linhas.map((l) => (l.chave === chave ? { ...l, ...parte } : l)));

  return (
    <View>
      <Text style={styles.titulo}>Preços</Text>
      <Text style={styles.ajuda}>
        Pode ter vários. Ex.: R$ 20 a hora, R$ 50 por 4 horas e R$ 60 a diária. O cliente escolhe na hora de alugar.
      </Text>

      {linhas.map((l, i) => (
        <View key={l.chave} style={[styles.linha, erros[l.chave] && styles.linhaErro, l.salvo && styles.linhaSalva]}>
          <View style={styles.topo}>
            <View style={{ flex: 1 }}>
              <Escolha
                compacto
                opcoes={[
                  { valor: 'hora', rotulo: 'Hora' },
                  { valor: 'periodo', rotulo: 'Período' },
                  { valor: 'diaria', rotulo: 'Diária' },
                ]}
                valor={l.modalidade}
                onChange={(modalidade) => !l.salvo && mudar(l.chave, { modalidade })}
              />
            </View>
            {!l.salvo && (
              <Pressable
                onPress={() => onChange(linhas.filter((x) => x.chave !== l.chave))}
                style={styles.remover}
                android_ripple={{ color: 'rgba(215,38,30,0.15)', borderless: true }}
                accessibilityRole="button"
                accessibilityLabel={`Remover preço ${i + 1}`}
              >
                <MaterialCommunityIcons name="close" size={24} color={colors.tintaSuave} />
              </Pressable>
            )}
          </View>

          {l.modalidade === 'periodo' && (
            <View style={styles.bloco}>
              <Text style={styles.blocoTexto}>Bloco de</Text>
              <Contador
                valor={l.horas}
                onChange={(horas) => mudar(l.chave, { horas })}
                min={1}
                max={720}
                sufixo="h"
                rotuloAcessivel="Duração do bloco em horas"
              />
            </View>
          )}

          <Campo
            rotulo={rotuloValor(l)}
            prefixo="R$"
            placeholder="0"
            value={l.valor}
            editable={!l.salvo}
            onChangeText={(v) => mudar(l.chave, { valor: v.replace(/[^\d,.]/g, '') })}
            keyboardType="decimal-pad"
            maxLength={10}
            erro={!!erros[l.chave]}
            ajuda={l.salvo ? 'Já gravado.' : erros[l.chave]}
          />
        </View>
      ))}

      <Pressable
        onPress={() => onChange([...linhas, novaLinha(linhas)])}
        style={styles.adicionar}
        android_ripple={{ color: 'rgba(14,42,71,0.12)' }}
        accessibilityRole="button"
      >
        <MaterialCommunityIcons name="plus" size={22} color={colors.tinta} />
        <Text style={styles.adicionarTexto}>{linhas.length ? 'Outro preço' : 'Adicionar preço'}</Text>
      </Pressable>
    </View>
  );
}

const styles = StyleSheet.create({
  titulo: { fontFamily: fonts.titulo, fontSize: size.destaque + 2, color: colors.tinta, marginTop: space.xs },
  ajuda: {
    fontFamily: fonts.texto,
    fontSize: size.pequeno + 1,
    lineHeight: 21,
    color: colors.tintaSuave,
    marginTop: 2,
    marginBottom: 12,
  },
  linha: {
    backgroundColor: colors.papel,
    borderRadius: 14,
    borderWidth: 1.5,
    borderColor: colors.linha,
    padding: 12,
    paddingBottom: 0,
    marginBottom: 10,
  },
  linhaErro: { borderColor: colors.sinal },
  linhaSalva: { opacity: 0.6 },
  topo: { flexDirection: 'row', alignItems: 'center', gap: 4, marginBottom: 12 },
  remover: {
    width: toque.minimo,
    height: toque.minimo,
    alignItems: 'center',
    justifyContent: 'center',
  },
  bloco: { flexDirection: 'row', alignItems: 'center', gap: space.sm, marginBottom: 12 },
  blocoTexto: { fontFamily: fonts.textoForte, fontSize: size.corpo, color: colors.tinta },
  adicionar: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'center',
    gap: 6,
    minHeight: toque.minimo + 4,
    borderRadius: raio.botao,
    borderWidth: 1.5,
    borderStyle: 'dashed',
    borderColor: colors.tinta,
    marginBottom: 18,
  },
  adicionarTexto: { fontFamily: fonts.textoForte, fontSize: size.corpo, color: colors.tinta },
});
