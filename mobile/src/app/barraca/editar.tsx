import { useEffect, useState } from 'react';
import { Alert, ScrollView, StyleSheet, View } from 'react-native';
import { useLocalSearchParams, useRouter } from 'expo-router';
import { Barraca, BarracaInput, barracasApi } from '../../api/barracas';
import { mensagemDe } from '../../api/http';
import { Aviso } from '../../components/Aviso';
import { Botao } from '../../components/Botao';
import { Campo } from '../../components/Campo';
import { Interruptor } from '../../components/Interruptor';
import { Tela } from '../../components/Tela';
import { space } from '../../theme';

type Form = Record<'nome' | 'descricao' | 'telefone' | 'praia' | 'cidade' | 'estado' | 'latitude' | 'longitude', string> & {
  ativa: boolean;
};

const vazio: Form = {
  nome: '', descricao: '', telefone: '', praia: '', cidade: '', estado: '', latitude: '', longitude: '', ativa: true,
};

function paraForm(b: Barraca): Form {
  return {
    nome: b.nome,
    descricao: b.descricao ?? '',
    telefone: b.telefone ?? '',
    praia: b.praia,
    cidade: b.cidade,
    estado: b.estado,
    latitude: b.latitude?.toString() ?? '',
    longitude: b.longitude?.toString() ?? '',
    ativa: b.ativa,
  };
}

function lerCoord(v: string): number | null {
  const n = Number(v.replace(',', '.'));
  return v.trim() === '' || Number.isNaN(n) ? null : n;
}

/** Cadastro (sem ?id) e edição (com ?id) da barraca. */
export default function EditarBarraca() {
  const { id } = useLocalSearchParams<{ id?: string }>();
  const router = useRouter();
  const [form, setForm] = useState<Form>(vazio);
  const [carregando, setCarregando] = useState(!!id);
  const [salvando, setSalvando] = useState(false);
  const [erro, setErro] = useState<string | null>(null);
  const [tentou, setTentou] = useState(false);

  useEffect(() => {
    if (!id) return;
    barracasApi
      .obter(id)
      .then((b) => setForm(paraForm(b)))
      .catch((e) => setErro(mensagemDe(e)))
      .finally(() => setCarregando(false));
  }, [id]);

  const set = <K extends keyof Form>(campo: K) => (valor: Form[K]) => setForm((f) => ({ ...f, [campo]: valor }));

  const faltando = {
    nome: form.nome.trim().length < 2,
    praia: !form.praia.trim(),
    cidade: !form.cidade.trim(),
    estado: form.estado.trim().length !== 2,
  };

  const salvar = async () => {
    setTentou(true);
    if (Object.values(faltando).some(Boolean)) return;

    const payload: BarracaInput = {
      nome: form.nome.trim(),
      descricao: form.descricao.trim() || null,
      telefone: form.telefone.trim() || null,
      praia: form.praia.trim(),
      cidade: form.cidade.trim(),
      estado: form.estado.trim().toUpperCase(),
      latitude: lerCoord(form.latitude),
      longitude: lerCoord(form.longitude),
      ativa: form.ativa,
    };

    setSalvando(true);
    setErro(null);
    try {
      if (id) {
        await barracasApi.atualizar(id, payload);
        router.back();
      } else {
        const nova = await barracasApi.criar(payload);
        // nova barraca: vai direto montar a tabela de preços
        router.replace({ pathname: '/barraca/[id]/tabela', params: { id: nova.id } });
      }
    } catch (e) {
      setErro(mensagemDe(e));
    } finally {
      setSalvando(false);
    }
  };

  const excluir = () => {
    if (!id) return;
    Alert.alert('Excluir barraca', `Excluir "${form.nome}"? Isso não pode ser desfeito.`, [
      { text: 'Manter', style: 'cancel' },
      {
        text: 'Excluir',
        style: 'destructive',
        onPress: async () => {
          try {
            await barracasApi.excluir(id);
            router.dismissTo('/');
          } catch (e) {
            setErro(mensagemDe(e));
          }
        },
      },
    ]);
  };

  return (
    <Tela
      titulo={id ? 'Editar barraca' : 'Cadastrar barraca'}
      onVoltar={() => router.back()}
      rodape={<Botao titulo={id ? 'Salvar alterações' : 'Cadastrar barraca'} onPress={salvar} carregando={salvando} desabilitado={carregando} />}
    >
      <ScrollView contentContainerStyle={styles.conteudo} keyboardShouldPersistTaps="handled">
        {erro && <Aviso texto={erro} />}

        <Campo
          rotulo="Nome da barraca"
          placeholder="Ex.: Barraca do Zé"
          value={form.nome}
          onChangeText={set('nome')}
          erro={tentou && faltando.nome}
          ajuda={tentou && faltando.nome ? 'Informe o nome (pelo menos 2 letras).' : undefined}
        />
        <Campo
          rotulo="Praia"
          placeholder="Ex.: Praia do Forte"
          value={form.praia}
          onChangeText={set('praia')}
          erro={tentou && faltando.praia}
          ajuda={tentou && faltando.praia ? 'Informe a praia.' : undefined}
        />
        <View style={styles.linha}>
          <View style={{ flex: 3 }}>
            <Campo
              rotulo="Cidade"
              value={form.cidade}
              onChangeText={set('cidade')}
              erro={tentou && faltando.cidade}
              ajuda={tentou && faltando.cidade ? 'Informe a cidade.' : undefined}
            />
          </View>
          <View style={{ flex: 1 }}>
            <Campo
              rotulo="UF"
              placeholder="RJ"
              value={form.estado}
              onChangeText={(v) => set('estado')(v.toUpperCase())}
              maxLength={2}
              autoCapitalize="characters"
              erro={tentou && faltando.estado}
              ajuda={tentou && faltando.estado ? '2 letras' : undefined}
            />
          </View>
        </View>
        <Campo
          rotulo="Telefone (opcional)"
          placeholder="(21) 99999-0000"
          value={form.telefone}
          onChangeText={set('telefone')}
          keyboardType="phone-pad"
        />
        <Campo
          rotulo="Descrição (opcional)"
          value={form.descricao}
          onChangeText={set('descricao')}
          multiline
          style={{ minHeight: 88, textAlignVertical: 'top' }}
        />
        <View style={styles.linha}>
          <View style={{ flex: 1 }}>
            <Campo rotulo="Latitude (opcional)" value={form.latitude} onChangeText={set('latitude')} keyboardType="numbers-and-punctuation" />
          </View>
          <View style={{ flex: 1 }}>
            <Campo rotulo="Longitude (opcional)" value={form.longitude} onChangeText={set('longitude')} keyboardType="numbers-and-punctuation" />
          </View>
        </View>
        <Interruptor
          rotulo="Barraca ativa"
          descricao="Desative quando a barraca não estiver funcionando."
          valor={form.ativa}
          onChange={set('ativa')}
        />

        {id && <Botao titulo="Excluir barraca" variante="perigo" onPress={excluir} />}
      </ScrollView>
    </Tela>
  );
}

const styles = StyleSheet.create({
  conteudo: { paddingHorizontal: space.md + 4, paddingBottom: space.xl },
  linha: { flexDirection: 'row', gap: 12 },
});
