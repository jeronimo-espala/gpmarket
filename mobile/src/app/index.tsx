import { useCallback, useState } from 'react';
import { FlatList, Pressable, RefreshControl, StyleSheet, Text, View } from 'react-native';
import { useFocusEffect, useRouter } from 'expo-router';
import { useSafeAreaInsets } from 'react-native-safe-area-context';
import { MaterialCommunityIcons } from '@expo/vector-icons';
import { Barraca, barracasApi } from '../api/barracas';
import { mensagemDe } from '../api/http';
import { Aviso } from '../components/Aviso';
import { Campo } from '../components/Campo';
import { IconeAcao } from '../components/Tela';
import { useSessao } from '../features/sessao/SessaoContext';
import { Toldo } from '../components/Toldo';
import { colors, fonts, size, space, toque } from '../theme';
import { usePuxarParaAtualizar } from '../lib/usePuxarParaAtualizar';

// A barraca única abre sozinha só na primeira vez de cada usuário no app; voltar à lista não reabre.
let abriuUnicaPara: string | null = null;

export default function EscolherBarraca() {
  const router = useRouter();
  const { usuario, sair } = useSessao();
  const insets = useSafeAreaInsets();
  const [barracas, setBarracas] = useState<Barraca[] | null>(null);
  const [busca, setBusca] = useState('');
  const [erro, setErro] = useState<string | null>(null);
  const [saindo, setSaindo] = useState(false);

  const carregar = useCallback(async () => {
    setErro(null);
    try {
      const lista = await barracasApi.listar();
      setBarracas(lista);
      if (lista.length === 1 && usuario && abriuUnicaPara !== usuario.id) {
        abriuUnicaPara = usuario.id;
        router.push({ pathname: '/barraca/[id]', params: { id: lista[0].id } });
      }
    } catch (e) {
      setErro(mensagemDe(e));
    }
  }, [router, usuario]);

  // recarrega sempre que a tela volta ao foco
  useFocusEffect(
    useCallback(() => {
      carregar();
    }, [carregar]),
  );
  const { puxando, aoPuxar } = usePuxarParaAtualizar(carregar);

  const termo = busca.trim().toLowerCase();
  const filtradas = (barracas ?? []).filter(
    (b) => !termo || `${b.nome} ${b.praia} ${b.cidade}`.toLowerCase().includes(termo),
  );
  const mostrarBusca = (barracas?.length ?? 0) > 5;

  return (
    <View style={[styles.tela, { paddingTop: insets.top }]}>
      <Toldo faixa={40} altura={30} />

      <FlatList
        data={filtradas}
        keyExtractor={(b) => b.id}
        contentContainerStyle={styles.lista}
        refreshControl={
          <RefreshControl refreshing={puxando} onRefresh={aoPuxar} colors={[colors.tinta]} />
        }
        ListHeaderComponent={
          <View>
            <View style={styles.topo}>
              <Text style={styles.titulo} accessibilityRole="header">
                Suas barracas
              </Text>
              <IconeAcao icone="key-outline" rotulo="Trocar senha" onPress={() => router.push('/senha')} />
              <IconeAcao
                icone="logout"
                rotulo="Sair"
                desabilitado={saindo}
                onPress={async () => {
                  if (saindo) return;
                  setSaindo(true);
                  try {
                    await sair();
                  } finally {
                    setSaindo(false);
                  }
                }}
              />
            </View>
            {erro && <Aviso texto={erro} />}
            {mostrarBusca && (
              <Campo
                rotulo="Buscar"
                placeholder="Nome, praia ou cidade"
                value={busca}
                onChangeText={setBusca}
                returnKeyType="search"
              />
            )}
          </View>
        }
        ItemSeparatorComponent={() => <View style={styles.divisoria} />}
        ListEmptyComponent={
          barracas && !erro ? (
            <Text style={styles.vazio}>
              {termo
                ? `Nenhuma barraca com "${busca.trim()}".`
                : 'Você ainda não está em nenhuma barraca. Fale com o administrador.'}
            </Text>
          ) : undefined
        }
        renderItem={({ item }) => (
          <Pressable
            onPress={() => router.push({ pathname: '/barraca/[id]', params: { id: item.id } })}
            android_ripple={{ color: 'rgba(14,42,71,0.08)' }}
            style={styles.linha}
            accessibilityRole="button"
            accessibilityHint="Abre a barraca"
          >
            <View style={{ flex: 1 }}>
              <Text style={[styles.nome, !item.ativa && styles.inativa]}>{item.nome}</Text>
              <Text style={styles.local}>
                {item.praia}, {item.cidade}/{item.estado}
                {!item.ativa && '  (desativada)'}
              </Text>
            </View>
            <MaterialCommunityIcons name="chevron-right" size={28} color={colors.tinta} />
          </Pressable>
        )}
      />
    </View>
  );
}

const styles = StyleSheet.create({
  tela: { flex: 1, backgroundColor: colors.areia },
  lista: { paddingHorizontal: space.md + 4, paddingBottom: space.lg },
  topo: { flexDirection: 'row', alignItems: 'center', gap: space.xs, marginTop: space.md, marginBottom: space.md },
  titulo: {
    flex: 1,
    fontFamily: fonts.numero,
    fontSize: size.grande,
    color: colors.tinta,
  },
  linha: {
    flexDirection: 'row',
    alignItems: 'center',
    minHeight: toque.principal + 8,
    paddingVertical: 12,
  },
  nome: { fontFamily: fonts.titulo, fontSize: 26, color: colors.tinta },
  inativa: { color: colors.tintaSuave },
  local: { fontFamily: fonts.textoMedio, fontSize: size.corpo, color: colors.tintaSuave, marginTop: 2 },
  divisoria: { height: 1.5, backgroundColor: colors.linha },
  vazio: {
    fontFamily: fonts.texto,
    fontSize: size.destaque,
    lineHeight: 28,
    color: colors.tinta,
    marginTop: space.sm,
    maxWidth: 320,
  },
});
