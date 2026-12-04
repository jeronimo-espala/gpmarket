import { useCallback, useEffect, useState } from 'react';
import {
  ActivityIndicator,
  Alert,
  FlatList,
  Pressable,
  RefreshControl,
  StyleSheet,
  Text,
  TextInput,
  View,
} from 'react-native';
import { Barraca, barracasApi } from '../api/barracas';
import { colors } from '../theme';

type Props = {
  onNova: () => void;
  onEditar: (barraca: Barraca) => void;
};

export function BarracaListScreen({ onNova, onEditar }: Props) {
  const [barracas, setBarracas] = useState<Barraca[]>([]);
  const [busca, setBusca] = useState('');
  const [carregando, setCarregando] = useState(true);
  const [erro, setErro] = useState<string | null>(null);

  const carregar = useCallback(async (termo: string) => {
    setCarregando(true);
    setErro(null);
    try {
      setBarracas(await barracasApi.listar(termo.trim() || undefined));
    } catch (e) {
      setErro(e instanceof Error ? e.message : 'Falha ao carregar');
    } finally {
      setCarregando(false);
    }
  }, []);

  useEffect(() => {
    const t = setTimeout(() => carregar(busca), 300);
    return () => clearTimeout(t);
  }, [busca, carregar]);

  const confirmarExclusao = (b: Barraca) => {
    Alert.alert('Excluir barraca', `Deseja excluir "${b.nome}"?`, [
      { text: 'Cancelar', style: 'cancel' },
      {
        text: 'Excluir',
        style: 'destructive',
        onPress: async () => {
          try {
            await barracasApi.excluir(b.id);
            setBarracas((atual) => atual.filter((x) => x.id !== b.id));
          } catch (e) {
            Alert.alert('Erro', e instanceof Error ? e.message : 'Falha ao excluir');
          }
        },
      },
    ]);
  };

  return (
    <View style={styles.container}>
      <View style={styles.header}>
        <Text style={styles.title}>Barracas</Text>
        <Pressable style={styles.addButton} onPress={onNova}>
          <Text style={styles.addButtonText}>+ Nova</Text>
        </Pressable>
      </View>

      <TextInput
        style={styles.search}
        placeholder="Buscar por nome, praia ou cidade"
        value={busca}
        onChangeText={setBusca}
      />

      {erro && <Text style={styles.erro}>{erro}</Text>}

      {carregando && barracas.length === 0 ? (
        <ActivityIndicator style={{ marginTop: 32 }} />
      ) : (
        <FlatList
          data={barracas}
          keyExtractor={(b) => b.id}
          refreshControl={
            <RefreshControl refreshing={carregando} onRefresh={() => carregar(busca)} />
          }
          ListEmptyComponent={
            !erro ? <Text style={styles.vazio}>Nenhuma barraca cadastrada.</Text> : undefined
          }
          renderItem={({ item }) => (
            <Pressable
              style={styles.card}
              onPress={() => onEditar(item)}
              onLongPress={() => confirmarExclusao(item)}
            >
              <View style={{ flex: 1 }}>
                <Text style={styles.cardTitle}>{item.nome}</Text>
                <Text style={styles.cardSub}>
                  {item.praia} · {item.cidade}/{item.estado}
                </Text>
                {item.telefone && <Text style={styles.cardSub}>{item.telefone}</Text>}
              </View>
              <View style={[styles.badge, !item.ativa && styles.badgeInativa]}>
                <Text style={styles.badgeText}>{item.ativa ? 'Ativa' : 'Inativa'}</Text>
              </View>
            </Pressable>
          )}
        />
      )}
      <Text style={styles.dica}>Toque para editar · segure para excluir</Text>
    </View>
  );
}

const styles = StyleSheet.create({
  container: { flex: 1, padding: 16 },
  header: { flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center' },
  title: { fontSize: 28, fontWeight: '700', color: colors.text },
  addButton: {
    backgroundColor: colors.primary,
    paddingHorizontal: 16,
    paddingVertical: 8,
    borderRadius: 8,
  },
  addButtonText: { color: '#fff', fontWeight: '600' },
  search: {
    marginVertical: 12,
    borderWidth: 1,
    borderColor: colors.border,
    borderRadius: 8,
    padding: 10,
    backgroundColor: '#fff',
  },
  erro: { color: colors.danger, marginBottom: 8 },
  vazio: { textAlign: 'center', marginTop: 32, color: colors.muted },
  card: {
    flexDirection: 'row',
    alignItems: 'center',
    backgroundColor: '#fff',
    padding: 14,
    borderRadius: 10,
    marginBottom: 10,
    borderWidth: 1,
    borderColor: colors.border,
  },
  cardTitle: { fontSize: 16, fontWeight: '600', color: colors.text },
  cardSub: { color: colors.muted, marginTop: 2 },
  badge: {
    backgroundColor: colors.success,
    paddingHorizontal: 8,
    paddingVertical: 4,
    borderRadius: 6,
  },
  badgeInativa: { backgroundColor: colors.muted },
  badgeText: { color: '#fff', fontSize: 12, fontWeight: '600' },
  dica: { textAlign: 'center', color: colors.muted, fontSize: 12, paddingTop: 8 },
});
