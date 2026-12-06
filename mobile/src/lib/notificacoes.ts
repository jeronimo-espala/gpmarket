import { useEffect } from 'react';
import { Platform } from 'react-native';
import { isRunningInExpoGo } from 'expo';
import Constants from 'expo-constants';
import { useRouter } from 'expo-router';
import { dispositivosApi } from '../api/dispositivos';

/**
 * Notificações push do pedido de encerramento (o backend manda pela Expo).
 *
 * O push não funciona no Expo Go do Android (só num APK/build de desenvolvimento). Lá, e na web,
 * tudo aqui vira nada: nem carrega o expo-notifications, que só de importar já avisa no console.
 */
const suportado = Platform.OS !== 'web' && !isRunningInExpoGo();

/** Mesmo nome do canal que o backend manda em channelId (NotificadorPedidoEncerramento.Canal). */
const CANAL = 'pedidos';

type Notifications = typeof import('expo-notifications');
let modulo: Promise<Notifications> | null = null;
const carregar = () => (modulo ??= import('expo-notifications'));

function avisar(e: unknown) {
  if (__DEV__) console.warn('[notificacoes]', e);
}

/** Mostra a notificação também com o app aberto. Chamar uma vez, na inicialização. */
export function configurarNotificacoes(): void {
  if (!suportado) return;
  carregar()
    .then((N) =>
      N.setNotificationHandler({
        handleNotification: async () => ({
          shouldShowBanner: true,
          shouldShowList: true,
          shouldPlaySound: true,
          shouldSetBadge: false,
        }),
      }),
    )
    .catch(avisar);
}

/**
 * Registra este celular na barraca para receber os pedidos de encerramento.
 * Sem permissão, sem projectId (EAS) ou sem conexão: não faz nada. Nunca lança.
 */
export async function registrarCelular(barracaId: string): Promise<void> {
  if (!suportado) return;
  try {
    const N = await carregar();

    // Android 13+: o pedido de permissão só aparece depois que existe um canal.
    if (Platform.OS === 'android') {
      await N.setNotificationChannelAsync(CANAL, {
        name: 'Pedidos de encerramento',
        importance: N.AndroidImportance.MAX,
        vibrationPattern: [0, 250, 250, 250],
      });
    }

    let { granted } = await N.getPermissionsAsync();
    if (!granted) ({ granted } = await N.requestPermissionsAsync());
    if (!granted) return;

    const projectId = Constants.expoConfig?.extra?.eas?.projectId ?? Constants.easConfig?.projectId;
    if (!projectId) return;

    const { data: token } = await N.getExpoPushTokenAsync({ projectId });
    await dispositivosApi.registrar(barracaId, token, Platform.OS === 'ios' ? 'ios' : 'android');
  } catch (e) {
    avisar(e);
  }
}

/**
 * Token push deste celular, para o logout remover os registros dele.
 * Nunca pede permissão e nunca lança: null se não houver token (Expo Go, web, sem permissão...).
 */
export async function tokenPushAtual(): Promise<string | null> {
  if (!suportado) return null;
  try {
    const N = await carregar();
    const { granted } = await N.getPermissionsAsync();
    if (!granted) return null;
    const projectId = Constants.expoConfig?.extra?.eas?.projectId ?? Constants.easConfig?.projectId;
    if (!projectId) return null;
    const { data } = await N.getExpoPushTokenAsync({ projectId });
    return data;
  } catch (e) {
    avisar(e);
    return null;
  }
}

/** Tocar na notificação abre o aluguel (com o app fechado ou aberto). Usar no layout raiz. */
export function useAbrirAluguelPelaNotificacao(): void {
  const router = useRouter();

  useEffect(() => {
    if (!suportado) return;
    let ativo = true;
    let remover: (() => void) | undefined;

    carregar()
      .then(async (N) => {
        const abrir = (r: import('expo-notifications').NotificationResponse | null) => {
          if (!r || r.actionIdentifier !== N.DEFAULT_ACTION_IDENTIFIER) return;
          const id = r.notification.request.content.data?.aluguelId;
          if (typeof id !== 'string') return;
          router.push({ pathname: '/aluguel/[id]', params: { id } });
          N.clearLastNotificationResponseAsync().catch(avisar);
        };

        // App aberto pela notificação (estava fechado).
        const ultima = await N.getLastNotificationResponseAsync();
        if (!ativo) return;
        abrir(ultima);

        const assinatura = N.addNotificationResponseReceivedListener(abrir);
        remover = () => assinatura.remove();
        if (!ativo) remover();
      })
      .catch(avisar);

    return () => {
      ativo = false;
      remover?.();
    };
  }, [router]);
}
