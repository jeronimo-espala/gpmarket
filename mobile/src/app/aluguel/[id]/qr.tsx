import { useCallback, useEffect, useState } from 'react';
import {
  ActivityIndicator,
  Platform,
  Pressable,
  Share,
  StyleSheet,
  Text,
  View,
  useWindowDimensions,
} from 'react-native';
import { useFocusEffect, useLocalSearchParams, useRouter } from 'expo-router';
import { useSafeAreaInsets } from 'react-native-safe-area-context';
import * as Brightness from 'expo-brightness';
import * as Haptics from 'expo-haptics';
import QRCode from 'react-native-qrcode-svg';
import { MaterialCommunityIcons } from '@expo/vector-icons';
import { Aluguel, alugueisApi } from '../../../api/alugueis';
import { barracasApi } from '../../../api/barracas';
import { mensagemDe } from '../../../api/http';
import { Aviso } from '../../../components/Aviso';
import { Botao } from '../../../components/Botao';
import { Toldo } from '../../../components/Toldo';
import { resumoItens } from '../../../features/aluguel/FichaAluguel';
import { textosQr } from '../../../features/aluguel/textosQr';
import { abrirWhatsApp } from '../../../lib/whatsapp';
import { reais } from '../../../lib/formato';
import { colors, fonts, size, space } from '../../../theme';

// Enquanto o QR está na tela, confere se o cliente já mandou a localização (só se a barraca usa).
const CONFERIR_MS = 4000;

/**
 * QR para o cliente ler com a câmera. Tela toda amarela e brilho no máximo:
 * no sol forte, a câmera do cliente precisa de contraste para ler o código.
 */
export default function QrAluguel() {
  // receber=1: aluguel pago no Pix na hora; o cliente paga pela página e o dono confirma aqui.
  const { id, receber } = useLocalSearchParams<{ id: string; receber?: '1' }>();
  const router = useRouter();
  const insets = useSafeAreaInsets();
  const { width } = useWindowDimensions();
  const [aluguel, setAluguel] = useState<Aluguel | null>(null);
  const [erro, setErro] = useState<string | null>(null);
  // Se a barraca usa a localização do cliente; null enquanto não sabe (conta como não).
  const [usaLocal, setUsaLocal] = useState<boolean | null>(null);
  const [confirmando, setConfirmando] = useState(false);
  const [erroRecebi, setErroRecebi] = useState<string | null>(null);

  // Brilho máximo só nesta tela; ao sair, volta ao do sistema.
  useFocusEffect(
    useCallback(() => {
      let anterior: number | null = null;
      Brightness.getBrightnessAsync()
        .then((b) => {
          anterior = b;
          return Brightness.setBrightnessAsync(1);
        })
        .catch(() => {});
      return () => {
        if (Platform.OS === 'android') Brightness.restoreSystemBrightnessAsync().catch(() => {});
        else if (anterior !== null) Brightness.setBrightnessAsync(anterior).catch(() => {});
      };
    }, []),
  );

  // No foco, e não só ao abrir: ao voltar da tela do Pix, o aluguel pode já estar pago.
  useFocusEffect(
    useCallback(() => {
      let vivo = true;
      alugueisApi
        .obter(id)
        .then((a) => {
          if (!vivo) return;
          setAluguel(a);
          setErro(null);
          return barracasApi.obter(a.barracaId).then((b) => vivo && setUsaLocal(b.localizacaoCliente));
        })
        .catch((e) => vivo && setErro(mensagemDe(e)));
      return () => {
        vivo = false;
      };
    }, [id]),
  );

  // Só com a localização ligada: confere de tempos em tempos se o cliente já mandou.
  useEffect(() => {
    if (usaLocal !== true) return;
    let vivo = true;
    let recebida = false;
    const buscar = () =>
      alugueisApi
        .obter(id)
        .then((a) => {
          if (!vivo) return;
          if (!recebida && a.latitude != null) {
            recebida = true;
            Haptics.performAndroidHapticsAsync(Haptics.AndroidHaptics.Confirm).catch(() => {});
          }
          setAluguel(a);
          setErro(null);
        })
        .catch((e) => vivo && setErro(mensagemDe(e)));
    buscar();
    const t = setInterval(() => !recebida && buscar(), CONFERIR_MS);
    return () => {
      vivo = false;
      clearInterval(t);
    };
  }, [id, usaLocal]);

  const lado = Math.min(width - 96, 320);
  const recebida = aluguel?.latitude != null;
  const textos = textosQr(usaLocal === true);
  const mensagem = textos.mensagem;

  const modoReceber = receber === '1' && !!aluguel && aluguel.pagoEm === null;
  // Sem localização e já pago, o QR só serve para o cliente pedir o encerramento: dá para pular.
  const podePular = usaLocal === false && !!aluguel && aluguel.pagoEm !== null;

  const confirmarRecebi = async () => {
    setConfirmando(true);
    setErroRecebi(null);
    try {
      setAluguel(await alugueisApi.receber(id, 'pix'));
      Haptics.performAndroidHapticsAsync(Haptics.AndroidHaptics.Confirm).catch(() => {});
    } catch (e) {
      setErroRecebi(mensagemDe(e));
    } finally {
      setConfirmando(false);
    }
  };

  const mostrarPix = () => router.push({ pathname: '/aluguel/[id]/pix', params: { id, receber: '1' } });

  const compartilhar = () => {
    if (!aluguel) return;
    Share.share({ message: mensagem(aluguel.linkCliente) }).catch(() => {});
  };

  const whatsApp = () => {
    if (!aluguel?.clienteTelefone) return;
    abrirWhatsApp(aluguel.clienteTelefone, mensagem(aluguel.linkCliente)).catch(() => {});
  };

  return (
    <View style={[styles.tela, { paddingBottom: insets.bottom + space.md }]}>
      <View style={{ paddingTop: insets.top, backgroundColor: colors.tinta }}>
        <Toldo faixa={34} altura={14} cores={[colors.tinta, colors.papel]} />
      </View>
      {podePular && (
        <Pressable
          onPress={() => router.back()}
          accessibilityRole="button"
          hitSlop={12}
          style={[styles.pular, { top: insets.top + 26 }]}
        >
          <Text style={styles.pularTexto}>Pular</Text>
        </Pressable>
      )}

      <View style={styles.meio}>
        <Text style={styles.titulo} accessibilityRole="header">
          Mostre para o cliente
        </Text>
        <Text style={styles.texto}>
          {modoReceber ? `${textos.explicacao} Na página ele copia o Pix e te manda o comprovante.` : textos.explicacao}
        </Text>

        <View style={[styles.cartao, { width: lado + 40 }]}>
          {aluguel ? (
            <QRCode
              value={aluguel.linkCliente}
              size={lado}
              color={colors.tinta}
              backgroundColor={colors.papel}
              ecl="M"
            />
          ) : (
            <View style={{ width: lado, height: lado, alignItems: 'center', justifyContent: 'center' }}>
              {!erro && <ActivityIndicator size="large" color={colors.tinta} />}
            </View>
          )}
        </View>

        {erro && !aluguel && <Aviso texto={erro} />}
        {aluguel && (
          <Text style={styles.itens} numberOfLines={2}>
            {resumoItens(aluguel)}
          </Text>
        )}

        {usaLocal === true && (
          <View style={[styles.status, recebida && styles.statusOk]} accessibilityLiveRegion="polite">
            {recebida ? (
              <MaterialCommunityIcons name="map-marker-check" size={22} color={colors.papel} />
            ) : (
              <ActivityIndicator size="small" color={colors.tinta} />
            )}
            <Text style={[styles.statusTexto, recebida && { color: colors.papel }]}>
              {recebida ? 'Localização recebida' : 'Esperando o cliente ler o código'}
            </Text>
          </View>
        )}
      </View>

      <View style={styles.rodape}>
        {erroRecebi && <Aviso texto={erroRecebi} />}
        {modoReceber && (
          <>
            <Botao
              titulo={`Recebi ${reais(aluguel!.valorTotal ?? 0)}`}
              variante="escuro"
              onPress={confirmarRecebi}
              carregando={confirmando}
            />
            <Botao titulo="Mostrar QR do Pix" variante="contorno" onPress={mostrarPix} desabilitado={confirmando} />
          </>
        )}
        <Botao
          titulo={recebida || usaLocal !== true ? 'Pronto' : 'Fechar'}
          variante={modoReceber ? 'contorno' : 'escuro'}
          onPress={() => router.back()}
        />
        {modoReceber ? null : aluguel?.clienteTelefone ? (
          <Botao titulo="Enviar o link pelo WhatsApp" variante="contorno" onPress={whatsApp} />
        ) : (
          <Botao titulo="Enviar o link por mensagem" variante="contorno" onPress={compartilhar} desabilitado={!aluguel} />
        )}
      </View>
    </View>
  );
}

const styles = StyleSheet.create({
  tela: { flex: 1, backgroundColor: colors.lona },
  meio: {
    flex: 1,
    alignItems: 'center',
    justifyContent: 'center',
    paddingHorizontal: space.lg,
  },
  titulo: {
    fontFamily: fonts.numero,
    fontSize: 38,
    color: colors.tinta,
    textAlign: 'center',
  },
  texto: {
    fontFamily: fonts.textoMedio,
    fontSize: size.corpo,
    lineHeight: 22,
    color: colors.tinta,
    textAlign: 'center',
    maxWidth: 330,
    marginTop: 4,
    marginBottom: space.lg,
  },
  cartao: {
    backgroundColor: colors.papel,
    borderRadius: 20,
    padding: 20,
    borderWidth: 3,
    borderColor: colors.tinta,
    alignItems: 'center',
  },
  itens: {
    fontFamily: fonts.textoForte,
    fontSize: size.corpo,
    color: colors.tinta,
    textAlign: 'center',
    marginTop: space.md,
  },
  status: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: space.sm,
    marginTop: space.md,
    paddingHorizontal: 14,
    paddingVertical: 8,
    borderRadius: 20,
    borderWidth: 1.5,
    borderColor: colors.tinta,
  },
  statusOk: { backgroundColor: colors.pago, borderColor: colors.pago },
  statusTexto: {
    fontFamily: fonts.textoForte,
    fontSize: size.pequeno + 1,
    color: colors.tinta,
  },
  rodape: { paddingHorizontal: space.md, gap: space.sm },
  pular: {
    position: 'absolute',
    right: space.md,
    paddingHorizontal: 14,
    paddingVertical: 8,
    borderRadius: 20,
    borderWidth: 2,
    borderColor: colors.tinta,
  },
  pularTexto: {
    fontFamily: fonts.textoForte,
    fontSize: size.corpo,
    color: colors.tinta,
  },
});
