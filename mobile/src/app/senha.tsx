import { useState } from 'react';
import { ScrollView, StyleSheet } from 'react-native';
import { useRouter } from 'expo-router';
import { authApi } from '../api/auth';
import { mensagemDe } from '../api/http';
import { Aviso } from '../components/Aviso';
import { Botao } from '../components/Botao';
import { Campo } from '../components/Campo';
import { Tela } from '../components/Tela';
import { useSessao } from '../features/sessao/SessaoContext';
import { REGRA_SENHA, problemaSenha } from '../lib/senha';
import { space } from '../theme';

export default function TrocarSenha() {
  const router = useRouter();
  const { usuario } = useSessao();
  const [atual, setAtual] = useState('');
  const [nova, setNova] = useState('');
  const [repetir, setRepetir] = useState('');
  const [salvando, setSalvando] = useState(false);
  const [erro, setErro] = useState<string | null>(null);
  const [tentou, setTentou] = useState(false);

  const problemaNova = problemaSenha(nova, usuario?.usuario ?? '');
  const diferente = repetir !== nova;

  const salvar = async () => {
    setTentou(true);
    setErro(null);
    if (!atual) return setErro('Informe a senha atual.');
    if (problemaNova) return;
    if (diferente) return;
    setSalvando(true);
    try {
      await authApi.trocarSenha(atual, nova);
      router.back();
    } catch (e) {
      setErro(mensagemDe(e));
      setSalvando(false);
    }
  };

  return (
    <Tela
      titulo="Trocar senha"
      onVoltar={() => router.back()}
      rodape={<Botao titulo="Salvar senha" onPress={salvar} carregando={salvando} />}
    >
      <ScrollView contentContainerStyle={styles.corpo} keyboardShouldPersistTaps="handled">
        {erro && <Aviso texto={erro} />}
        <Campo
          rotulo="Senha atual"
          value={atual}
          onChangeText={setAtual}
          secureTextEntry
          autoCapitalize="none"
          autoCorrect={false}
          autoComplete="current-password"
          textContentType="password"
        />
        <Campo
          rotulo="Nova senha"
          value={nova}
          onChangeText={setNova}
          secureTextEntry
          autoCapitalize="none"
          autoCorrect={false}
          autoComplete="new-password"
          textContentType="newPassword"
          erro={tentou && !!problemaNova}
          ajuda={tentou && problemaNova ? `${problemaNova}\n${REGRA_SENHA}` : REGRA_SENHA}
        />
        <Campo
          rotulo="Repetir a nova senha"
          value={repetir}
          onChangeText={setRepetir}
          secureTextEntry
          autoCapitalize="none"
          autoCorrect={false}
          autoComplete="new-password"
          textContentType="newPassword"
          erro={tentou && diferente}
          ajuda={tentou && diferente ? 'As senhas não são iguais.' : undefined}
        />
      </ScrollView>
    </Tela>
  );
}

const styles = StyleSheet.create({
  corpo: { paddingHorizontal: space.md + 4, paddingBottom: space.lg },
});
