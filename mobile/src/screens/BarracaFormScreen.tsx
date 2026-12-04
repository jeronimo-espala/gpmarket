import { useState } from 'react';
import {
  ActivityIndicator,
  Alert,
  KeyboardAvoidingView,
  Platform,
  Pressable,
  ScrollView,
  StyleSheet,
  Switch,
  Text,
  TextInput,
  TextInputProps,
  View,
} from 'react-native';
import { Barraca, BarracaInput, barracasApi } from '../api/barracas';
import { colors } from '../theme';

type Props = {
  barraca?: Barraca; // presente = edição; ausente = criação
  onVoltar: () => void;
  onSalvo: () => void;
};

type FormState = Record<
  'nome' | 'descricao' | 'telefone' | 'praia' | 'cidade' | 'estado' | 'latitude' | 'longitude',
  string
> & { ativa: boolean };

function toForm(b?: Barraca): FormState {
  return {
    nome: b?.nome ?? '',
    descricao: b?.descricao ?? '',
    telefone: b?.telefone ?? '',
    praia: b?.praia ?? '',
    cidade: b?.cidade ?? '',
    estado: b?.estado ?? '',
    latitude: b?.latitude?.toString() ?? '',
    longitude: b?.longitude?.toString() ?? '',
    ativa: b?.ativa ?? true,
  };
}

function parseCoord(v: string): number | null {
  const n = Number(v.replace(',', '.'));
  return v.trim() === '' || Number.isNaN(n) ? null : n;
}

export function BarracaFormScreen({ barraca, onVoltar, onSalvo }: Props) {
  const [form, setForm] = useState<FormState>(() => toForm(barraca));
  const [salvando, setSalvando] = useState(false);
  const editando = !!barraca;

  const set = (campo: keyof FormState) => (valor: string | boolean) =>
    setForm((f) => ({ ...f, [campo]: valor }));

  const salvar = async () => {
    if (!form.nome.trim() || !form.praia.trim() || !form.cidade.trim() || form.estado.trim().length !== 2) {
      Alert.alert('Campos obrigatórios', 'Preencha nome, praia, cidade e UF (2 letras).');
      return;
    }

    const payload: BarracaInput = {
      nome: form.nome,
      descricao: form.descricao || null,
      telefone: form.telefone || null,
      praia: form.praia,
      cidade: form.cidade,
      estado: form.estado.toUpperCase(),
      latitude: parseCoord(form.latitude),
      longitude: parseCoord(form.longitude),
      ativa: form.ativa,
    };

    setSalvando(true);
    try {
      if (editando) await barracasApi.atualizar(barraca.id, payload);
      else await barracasApi.criar(payload);
      onSalvo();
    } catch (e) {
      Alert.alert('Erro ao salvar', e instanceof Error ? e.message : 'Falha desconhecida');
    } finally {
      setSalvando(false);
    }
  };

  return (
    <KeyboardAvoidingView
      style={{ flex: 1 }}
      behavior={Platform.OS === 'ios' ? 'padding' : undefined}
    >
      <ScrollView contentContainerStyle={styles.container} keyboardShouldPersistTaps="handled">
        <Pressable onPress={onVoltar}>
          <Text style={styles.voltar}>‹ Voltar</Text>
        </Pressable>
        <Text style={styles.title}>{editando ? 'Editar barraca' : 'Nova barraca'}</Text>

        <Campo label="Nome *" value={form.nome} onChangeText={set('nome')} />
        <Campo
          label="Descrição"
          value={form.descricao}
          onChangeText={set('descricao')}
          multiline
          style={[styles.input, { minHeight: 80, textAlignVertical: 'top' }]}
        />
        <Campo
          label="Telefone"
          value={form.telefone}
          onChangeText={set('telefone')}
          keyboardType="phone-pad"
        />
        <Campo label="Praia *" value={form.praia} onChangeText={set('praia')} />

        <View style={styles.row}>
          <View style={{ flex: 3 }}>
            <Campo label="Cidade *" value={form.cidade} onChangeText={set('cidade')} />
          </View>
          <View style={{ flex: 1 }}>
            <Campo
              label="UF *"
              value={form.estado}
              onChangeText={set('estado')}
              maxLength={2}
              autoCapitalize="characters"
            />
          </View>
        </View>

        <View style={styles.row}>
          <View style={{ flex: 1 }}>
            <Campo
              label="Latitude"
              value={form.latitude}
              onChangeText={set('latitude')}
              keyboardType="numbers-and-punctuation"
            />
          </View>
          <View style={{ flex: 1 }}>
            <Campo
              label="Longitude"
              value={form.longitude}
              onChangeText={set('longitude')}
              keyboardType="numbers-and-punctuation"
            />
          </View>
        </View>

        <View style={styles.switchRow}>
          <Text style={styles.label}>Ativa</Text>
          <Switch value={form.ativa} onValueChange={set('ativa')} />
        </View>

        <Pressable style={styles.salvar} onPress={salvar} disabled={salvando}>
          {salvando ? (
            <ActivityIndicator color="#fff" />
          ) : (
            <Text style={styles.salvarText}>Salvar</Text>
          )}
        </Pressable>
      </ScrollView>
    </KeyboardAvoidingView>
  );
}

function Campo({ label, style, ...props }: TextInputProps & { label: string }) {
  return (
    <View style={{ marginBottom: 12 }}>
      <Text style={styles.label}>{label}</Text>
      <TextInput style={style ?? styles.input} {...props} />
    </View>
  );
}

const styles = StyleSheet.create({
  container: { padding: 16, paddingBottom: 48 },
  voltar: { color: colors.primary, fontSize: 16, marginBottom: 8 },
  title: { fontSize: 24, fontWeight: '700', color: colors.text, marginBottom: 16 },
  label: { fontWeight: '600', color: colors.text, marginBottom: 4 },
  input: {
    borderWidth: 1,
    borderColor: colors.border,
    borderRadius: 8,
    padding: 10,
    backgroundColor: '#fff',
  },
  row: { flexDirection: 'row', gap: 12 },
  switchRow: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
    marginVertical: 8,
  },
  salvar: {
    backgroundColor: colors.primary,
    padding: 14,
    borderRadius: 10,
    alignItems: 'center',
    marginTop: 16,
  },
  salvarText: { color: '#fff', fontWeight: '700', fontSize: 16 },
});
