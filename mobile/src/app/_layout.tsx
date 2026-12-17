import { useEffect } from 'react';
import { Stack } from 'expo-router';
import { StatusBar } from 'expo-status-bar';
import * as SplashScreen from 'expo-splash-screen';
import { useFonts } from 'expo-font';
import { Barlow_400Regular } from '@expo-google-fonts/barlow/400Regular';
import { Barlow_500Medium } from '@expo-google-fonts/barlow/500Medium';
import { Barlow_600SemiBold } from '@expo-google-fonts/barlow/600SemiBold';
import { BarlowCondensed_700Bold } from '@expo-google-fonts/barlow-condensed/700Bold';
import { BarlowCondensed_800ExtraBold } from '@expo-google-fonts/barlow-condensed/800ExtraBold';
import { configurarNotificacoes, useAbrirAluguelPelaNotificacao } from '../lib/notificacoes';
import { SessaoProvider, useSessao } from '../features/sessao/SessaoContext';
import { colors } from '../theme';

SplashScreen.preventAutoHideAsync();
configurarNotificacoes();

export default function RootLayout() {
  return (
    <SessaoProvider>
      <Raiz />
    </SessaoProvider>
  );
}

/** Só com sessão e a pilha montada: o toque na notificação espera o login e não se perde. */
function AbrirAluguelPelaNotificacao() {
  useAbrirAluguelPelaNotificacao();
  return null;
}

function Raiz() {
  const { usuario, carregando } = useSessao();
  const [carregadas, erro] = useFonts({
    Barlow_400Regular,
    Barlow_500Medium,
    Barlow_600SemiBold,
    BarlowCondensed_700Bold,
    BarlowCondensed_800ExtraBold,
  });

  useEffect(() => {
    if (carregadas || erro) SplashScreen.hideAsync();
  }, [carregadas, erro]);

  if ((!carregadas && !erro) || carregando) return null;

  return (
    <>
      <Stack
        screenOptions={{
          headerShown: false,
          contentStyle: { backgroundColor: colors.areia },
          animation: 'slide_from_right',
        }}
      >
        <Stack.Protected guard={!usuario} redirectTo="/">
          <Stack.Screen name="login" />
        </Stack.Protected>
        <Stack.Protected guard={!!usuario} redirectTo="/login">
          <Stack.Screen name="index" />
          <Stack.Screen name="senha" />
          <Stack.Screen name="barraca/editar" />
          <Stack.Screen name="barraca/[id]" />
          <Stack.Screen name="aluguel/novo" />
          <Stack.Screen name="aluguel/a-receber" />
          <Stack.Screen name="aluguel/[id]/index" />
          <Stack.Screen name="aluguel/[id]/pix" />
          <Stack.Screen name="aluguel/[id]/qr" />
        </Stack.Protected>
      </Stack>
      {usuario && <AbrirAluguelPelaNotificacao />}
      <StatusBar style="dark" />
    </>
  );
}
