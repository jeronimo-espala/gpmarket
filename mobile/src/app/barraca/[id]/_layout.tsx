import { useCallback, useEffect, useState } from 'react';
import { ActivityIndicator, ColorValue, StyleSheet, View } from 'react-native';
import { Tabs, useFocusEffect, useLocalSearchParams, useRouter } from 'expo-router';
import { useSafeAreaInsets } from 'react-native-safe-area-context';
import { MaterialCommunityIcons } from '@expo/vector-icons';
import { Barraca, barracasApi } from '../../../api/barracas';
import { mensagemDe } from '../../../api/http';
import { Aviso } from '../../../components/Aviso';
import { Botao } from '../../../components/Botao';
import { Cabecalho, IconeAcao } from '../../../components/Tela';
import { BarracaContext } from '../../../features/barraca/BarracaContext';
import { registrarCelular } from '../../../lib/notificacoes';
import { colors, fonts, space } from '../../../theme';

type Icone = keyof typeof MaterialCommunityIcons.glyphMap;

const icone = (nome: Icone) =>
  function TabIcone({ color }: { color: ColorValue | null }) {
    return <MaterialCommunityIcons name={nome} size={26} color={color as string} />;
  };

export default function BarracaLayout() {
  const { id } = useLocalSearchParams<{ id: string }>();
  const router = useRouter();
  const insets = useSafeAreaInsets();
  const [barraca, setBarraca] = useState<Barraca | null>(null);
  const [erro, setErro] = useState<string | null>(null);

  const carregar = useCallback(() => {
    setErro(null);
    barracasApi
      .obter(id)
      .then(setBarraca)
      .catch((e) => setErro(mensagemDe(e)));
  }, [id]);

  // recarrega ao voltar da edição da barraca
  useFocusEffect(carregar);

  // Este celular passa a receber os pedidos de encerramento desta barraca (push).
  const barracaId = barraca?.id;
  useEffect(() => {
    if (barracaId) registrarCelular(barracaId);
  }, [barracaId]);

  return (
    <View style={[styles.tela, { paddingTop: insets.top }]}>
      <Cabecalho
        titulo={barraca?.nome ?? ''}
        subtitulo={barraca ? `${barraca.praia}, ${barraca.cidade}/${barraca.estado}` : undefined}
        onVoltar={() => router.back()}
        acao={
          barraca?.meuPapel === 'dono' && (
            <IconeAcao
              icone="pencil-outline"
              rotulo="Editar barraca"
              onPress={() => router.push({ pathname: '/barraca/editar', params: { id } })}
            />
          )
        }
      />

      {erro ? (
        <View style={styles.centro}>
          <Aviso texto={erro} />
          <Botao titulo="Tentar de novo" variante="contorno" onPress={carregar} />
        </View>
      ) : !barraca ? (
        <ActivityIndicator style={{ marginTop: space.xl }} color={colors.tinta} size="large" />
      ) : (
        <BarracaContext.Provider value={barraca}>
          <Tabs
            screenOptions={{
              headerShown: false,
              sceneStyle: { backgroundColor: colors.areia },
              tabBarActiveTintColor: colors.lona,
              tabBarInactiveTintColor: 'rgba(255,255,255,0.72)',
              tabBarStyle: {
                backgroundColor: colors.tinta,
                borderTopWidth: 0,
                height: 68 + insets.bottom,
                paddingTop: 8,
              },
              tabBarLabelStyle: { fontFamily: fonts.textoForte, fontSize: 13 },
              tabBarHideOnKeyboard: true,
            }}
          >
            <Tabs.Screen name="index" options={{ title: 'Na rua', tabBarIcon: icone('beach') }} />
            <Tabs.Screen name="historico" options={{ title: 'Histórico', tabBarIcon: icone('history') }} />
            <Tabs.Screen name="tabela" options={{ title: 'Tabela', tabBarIcon: icone('clipboard-list-outline') }} />
          </Tabs>
        </BarracaContext.Provider>
      )}
    </View>
  );
}

const styles = StyleSheet.create({
  tela: { flex: 1, backgroundColor: colors.areia },
  centro: { padding: space.md + 4 },
});
