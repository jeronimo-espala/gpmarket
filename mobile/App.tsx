import { useState } from 'react';
import { Platform, StatusBar as RNStatusBar, StyleSheet, View } from 'react-native';
import { StatusBar } from 'expo-status-bar';
import { Barraca } from './src/api/barracas';
import { BarracaFormScreen } from './src/screens/BarracaFormScreen';
import { BarracaListScreen } from './src/screens/BarracaListScreen';
import { colors } from './src/theme';

type Tela = { nome: 'lista' } | { nome: 'form'; barraca?: Barraca };

export default function App() {
  const [tela, setTela] = useState<Tela>({ nome: 'lista' });
  // muda a key para forçar a lista a recarregar depois de salvar
  const [versaoLista, setVersaoLista] = useState(0);

  return (
    <View style={styles.container}>
      {tela.nome === 'lista' ? (
        <BarracaListScreen
          key={versaoLista}
          onNova={() => setTela({ nome: 'form' })}
          onEditar={(barraca) => setTela({ nome: 'form', barraca })}
        />
      ) : (
        <BarracaFormScreen
          barraca={tela.barraca}
          onVoltar={() => setTela({ nome: 'lista' })}
          onSalvo={() => {
            setVersaoLista((v) => v + 1);
            setTela({ nome: 'lista' });
          }}
        />
      )}
      <StatusBar style="dark" />
    </View>
  );
}

const styles = StyleSheet.create({
  container: {
    flex: 1,
    backgroundColor: colors.background,
    paddingTop: Platform.OS === 'android' ? RNStatusBar.currentHeight ?? 24 : 54,
  },
});
