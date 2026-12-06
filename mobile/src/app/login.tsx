import { useRef, useState } from 'react';
import { ScrollView, StyleSheet, Text, TextInputInstance, View } from 'react-native';
import { useSafeAreaInsets } from 'react-native-safe-area-context';
import { mensagemDe } from '../api/http';
import { Aviso } from '../components/Aviso';
import { Botao } from '../components/Botao';
import { Campo } from '../components/Campo';
import { Toldo } from '../components/Toldo';
import { useSessao } from '../features/sessao/SessaoContext';
import { colors, fonts, size, space } from '../theme';

export default function Login() {
  const { entrar } = useSessao();
  const insets = useSafeAreaInsets();
  const senhaRef = useRef<TextInputInstance>(null);
  const [usuario, setUsuario] = useState('');
  const [senha, setSenha] = useState('');
  const [entrando, setEntrando] = useState(false);
  const [erro, setErro] = useState<string | null>(null);

  const enviar = async () => {
    if (!usuario.trim() || !senha) {
      setErro('Informe o usuário e a senha.');
      return;
    }
    setEntrando(true);
    setErro(null);
    try {
      await entrar(usuario, senha); // ao entrar, o layout troca para a tela inicial
    } catch (e) {
      setErro(mensagemDe(e));
      setEntrando(false);
    }
  };

  return (
    <View style={[styles.tela, { paddingTop: insets.top }]}>
      <Toldo faixa={40} altura={30} />
      <ScrollView
        contentContainerStyle={[styles.corpo, { paddingBottom: insets.bottom + space.lg }]}
        keyboardShouldPersistTaps="handled"
      >
        <Text style={styles.titulo} accessibilityRole="header">
          Entrar
        </Text>
        {erro && <Aviso texto={erro} />}
        <Campo
          rotulo="Usuário"
          value={usuario}
          onChangeText={setUsuario}
          autoCapitalize="none"
          autoCorrect={false}
          autoComplete="username"
          textContentType="username"
          returnKeyType="next"
          onSubmitEditing={() => senhaRef.current?.focus()}
        />
        <Campo
          ref={senhaRef}
          rotulo="Senha"
          value={senha}
          onChangeText={setSenha}
          secureTextEntry
          autoCapitalize="none"
          autoCorrect={false}
          autoComplete="current-password"
          textContentType="password"
          returnKeyType="go"
          onSubmitEditing={enviar}
        />
        <Botao titulo="Entrar" onPress={enviar} carregando={entrando} />
      </ScrollView>
    </View>
  );
}

const styles = StyleSheet.create({
  tela: { flex: 1, backgroundColor: colors.areia },
  corpo: { paddingHorizontal: space.md + 4 },
  titulo: {
    fontFamily: fonts.numero,
    fontSize: size.grande,
    color: colors.tinta,
    marginTop: space.md,
    marginBottom: space.md,
  },
});
