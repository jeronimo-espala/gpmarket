import { useCallback, useState } from 'react';
import { Pressable, RefreshControl, ScrollView, StyleSheet, Text, View } from 'react-native';
import { useFocusEffect } from 'expo-router';
import { MaterialCommunityIcons } from '@expo/vector-icons';
import { mensagemDe } from '../../../api/http';
import { Item, Preco, itensApi } from '../../../api/itens';
import { Aviso } from '../../../components/Aviso';
import { Botao } from '../../../components/Botao';
import { useBarraca } from '../../../features/barraca/BarracaContext';
import { ItemFolha } from '../../../features/tabela/ItemFolha';
import { ReposicaoFolha } from '../../../features/tabela/ReposicaoFolha';
import { textoEstoqueHoje } from '../../../lib/estoque';
import { AlvoPreco, PrecoFolha } from '../../../features/tabela/PrecoFolha';
import { nomeModalidade, reais } from '../../../lib/formato';
import { colors, fonts, size, space, toque } from '../../../theme';
import { usePuxarParaAtualizar } from '../../../lib/usePuxarParaAtualizar';

const ordemModalidade = { hora: 0, periodo: 1, diaria: 2 };
const ordenarPrecos = (precos: Preco[]) =>
  [...precos].sort(
    (a, b) =>
      ordemModalidade[a.modalidade] - ordemModalidade[b.modalidade] ||
      (a.duracaoHoras ?? 0) - (b.duracaoHoras ?? 0),
  );

/**
 * A tabela de preços da barraca, desenhada como a placa pintada que fica na frente dela.
 * Toque no item ou no preço para editar.
 */
export default function Tabela() {
  const barraca = useBarraca();
  const podeEditar = barraca.meuPapel === 'dono';
  const [itens, setItens] = useState<Item[] | null>(null);
  const [erro, setErro] = useState<string | null>(null);
  const [itemAberto, setItemAberto] = useState<Item | null | undefined>(undefined);
  const [precoAberto, setPrecoAberto] = useState<AlvoPreco>(undefined);
  const [reposicaoAberta, setReposicaoAberta] = useState<Item | undefined>(undefined);

  const carregar = useCallback(async () => {
    setErro(null);
    try {
      setItens(await itensApi.listar(barraca.id));
    } catch (e) {
      setErro(mensagemDe(e));
    }
  }, [barraca.id]);

  useFocusEffect(
    useCallback(() => {
      carregar();
    }, [carregar]),
  );
  const { puxando, aoPuxar } = usePuxarParaAtualizar(carregar);

  const aposSalvar = () => {
    setItemAberto(undefined);
    setPrecoAberto(undefined);
    setReposicaoAberta(undefined);
    carregar();
  };

  const vazia = itens?.length === 0;

  return (
    <View style={{ flex: 1 }}>
      <ScrollView
        contentContainerStyle={styles.conteudo}
        refreshControl={<RefreshControl refreshing={puxando} onRefresh={aoPuxar} colors={[colors.tinta]} />}
      >
        {erro && <Aviso texto={erro} />}

        {vazia && (
          <View style={styles.vazio}>
            <Text style={styles.vazioTitulo}>Monte sua tabela</Text>
            <Text style={styles.vazioTexto}>
              Cadastre o que você aluga (guarda-sol, cadeira, mesa) e os preços de cada um. Pode ter vários, ex.: R$ 20
              a hora, R$ 50 por 4 horas e R$ 60 a diária.
            </Text>
          </View>
        )}

        {!!itens?.length && (
          <>
            <View style={styles.placa}>
              {itens.map((item, i) => (
                <LinhaItem
                  key={item.id}
                  item={item}
                  primeiro={i === 0}
                  somenteLeitura={!podeEditar}
                  onEditar={() => setItemAberto(item)}
                  onEditarPreco={(preco) => setPrecoAberto({ item, preco })}
                  onNovoPreco={() => setPrecoAberto({ item })}
                  onRepor={() => setReposicaoAberta(item)}
                />
              ))}
            </View>
            {podeEditar && <Text style={styles.dica}>Toque num item ou num preço para editar.</Text>}
          </>
        )}
      </ScrollView>

      {itens && podeEditar && (
        <View style={styles.rodape}>
          <Botao titulo="Adicionar item" variante={vazia ? 'principal' : 'contorno'} onPress={() => setItemAberto(null)} />
        </View>
      )}

      <ItemFolha barracaId={barraca.id} item={itemAberto} onFechar={() => setItemAberto(undefined)} onSalvo={aposSalvar} />
      <PrecoFolha alvo={precoAberto} onFechar={() => setPrecoAberto(undefined)} onSalvo={aposSalvar} />
      <ReposicaoFolha item={reposicaoAberta} onFechar={() => setReposicaoAberta(undefined)} onSalvo={aposSalvar} />
    </View>
  );
}

type LinhaItemProps = {
  item: Item;
  primeiro: boolean;
  somenteLeitura: boolean;
  onEditar: () => void;
  onEditarPreco: (p: Preco) => void;
  onNovoPreco: () => void;
  onRepor: () => void;
};

function LinhaItem({ item, primeiro, somenteLeitura, onEditar, onEditarPreco, onNovoPreco, onRepor }: LinhaItemProps) {
  const precos = ordenarPrecos(item.precos);
  const estoqueHoje = textoEstoqueHoje(item.quantidadeTotal, item.reposicaoHoje);
  const semPrecoAtivo = item.ativo && !precos.some((p) => p.ativo);

  return (
    <View style={[styles.item, !primeiro && styles.itemSeparado]}>
      <Pressable
        onPress={onEditar}
        disabled={somenteLeitura}
        android_ripple={{ color: 'rgba(255,255,255,0.12)' }}
        style={styles.itemCabeca}
        accessibilityRole={somenteLeitura ? 'text' : 'button'}
        accessibilityLabel={`${item.nome}, ${item.quantidadeTotal} unidades${estoqueHoje ? `, ${estoqueHoje}` : ''}${item.ativo ? '' : ', desativado'}`}
        accessibilityHint={somenteLeitura ? undefined : 'Editar item'}
      >
        <Text style={[styles.itemNome, !item.ativo && styles.itemNomeInativo]} numberOfLines={2}>
          {item.nome}
        </Text>
        <Text style={[styles.itemQtd, !item.ativo && styles.apagado]}>{item.quantidadeTotal} un.</Text>
      </Pressable>
      {estoqueHoje && (
        <Text style={styles.estoqueHoje} importantForAccessibility="no">
          {estoqueHoje}
        </Text>
      )}
      {!item.ativo && <Text style={styles.nota}>Desativado: não aparece nos novos aluguéis.</Text>}

      {precos.map((p) => (
        <Pressable
          key={p.id}
          onPress={() => onEditarPreco(p)}
          disabled={somenteLeitura}
          android_ripple={{ color: 'rgba(255,255,255,0.12)' }}
          style={styles.preco}
          accessibilityRole={somenteLeitura ? 'text' : 'button'}
          accessibilityLabel={`${nomeModalidade(p.modalidade, p.duracaoHoras)}, ${reais(p.valor)}${p.ativo ? '' : ', desativado'}`}
          accessibilityHint={somenteLeitura ? undefined : 'Editar preço'}
        >
          <Text style={[styles.precoNome, !p.ativo && styles.apagado]}>
            {nomeModalidade(p.modalidade, p.duracaoHoras)}
          </Text>
          <Text style={styles.pontilhado} numberOfLines={1} ellipsizeMode="clip">
            {' .'.repeat(80)}
          </Text>
          <Text style={[styles.precoValor, !p.ativo && [styles.apagado, styles.riscado]]}>{reais(p.valor)}</Text>
        </Pressable>
      ))}

      {semPrecoAtivo && <Text style={styles.nota}>Sem preço ativo: ainda não dá para alugar este item.</Text>}

      {!somenteLeitura && (
      <Pressable
        onPress={onNovoPreco}
        style={styles.novoPreco}
        android_ripple={{ color: 'rgba(255,255,255,0.12)' }}
        accessibilityRole="button"
        accessibilityLabel={`Adicionar preço para ${item.nome}`}
      >
        <MaterialCommunityIcons name="plus" size={20} color={colors.lona} />
        <Text style={styles.novoPrecoTexto}>Adicionar preço</Text>
      </Pressable>
      )}

      {!somenteLeitura && item.ativo && (
        <Pressable
          onPress={onRepor}
          style={styles.novoPreco}
          android_ripple={{ color: 'rgba(255,255,255,0.12)' }}
          accessibilityRole="button"
          accessibilityLabel={`Repor ${item.nome} só para hoje`}
        >
          <MaterialCommunityIcons name="package-variant-plus" size={20} color={colors.lona} />
          <Text style={styles.novoPrecoTexto}>Repor hoje</Text>
        </Pressable>
      )}
    </View>
  );
}

const papelSuave = 'rgba(255,255,255,0.72)';

const styles = StyleSheet.create({
  conteudo: { paddingHorizontal: space.md, paddingTop: space.sm, paddingBottom: space.lg },

  placa: {
    backgroundColor: colors.tinta,
    borderRadius: 18,
    paddingHorizontal: space.md + 2,
    paddingVertical: space.sm,
  },
  item: { paddingVertical: space.sm },
  itemSeparado: { borderTopWidth: 1, borderTopColor: 'rgba(255,255,255,0.16)' },
  itemCabeca: {
    flexDirection: 'row',
    alignItems: 'baseline',
    justifyContent: 'space-between',
    gap: space.md,
    minHeight: toque.minimo,
    paddingTop: 6,
  },
  itemNome: { flex: 1, fontFamily: fonts.numero, fontSize: 30, lineHeight: 34, color: colors.lona },
  itemNomeInativo: { color: 'rgba(255,255,255,0.5)' },
  itemQtd: { fontFamily: fonts.textoForte, fontSize: size.corpo, color: papelSuave },

  preco: { flexDirection: 'row', alignItems: 'baseline', minHeight: toque.minimo, paddingVertical: 8 },
  precoNome: { fontFamily: fonts.textoMedio, fontSize: 18, color: colors.papel },
  pontilhado: {
    flex: 1,
    marginHorizontal: 6,
    fontFamily: fonts.texto,
    fontSize: 16,
    color: 'rgba(255,255,255,0.35)',
    overflow: 'hidden',
  },
  precoValor: {
    fontFamily: fonts.numero,
    fontSize: 28,
    color: colors.papel,
    fontVariant: ['tabular-nums'],
  },

  apagado: { opacity: 0.45 },
  riscado: { textDecorationLine: 'line-through' },
  nota: { fontFamily: fonts.texto, fontSize: size.pequeno, color: papelSuave, marginBottom: 4 },
  estoqueHoje: { fontFamily: fonts.textoMedio, fontSize: size.pequeno, color: colors.lona, marginBottom: 4 },

  novoPreco: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 6,
    minHeight: toque.minimo,
    alignSelf: 'flex-start',
    paddingRight: space.sm,
  },
  novoPrecoTexto: { fontFamily: fonts.textoForte, fontSize: size.corpo - 1, color: colors.lona },

  dica: {
    fontFamily: fonts.texto,
    fontSize: size.pequeno,
    color: colors.tintaSuave,
    textAlign: 'center',
    marginTop: space.md,
  },

  vazio: { paddingTop: space.lg, paddingHorizontal: space.xs, maxWidth: 360 },
  vazioTitulo: { fontFamily: fonts.titulo, fontSize: size.titulo, color: colors.tinta, marginBottom: space.sm },
  vazioTexto: { fontFamily: fonts.texto, fontSize: size.corpo + 1, lineHeight: 25, color: colors.tinta },

  rodape: { paddingHorizontal: space.md, paddingVertical: space.sm },
});
