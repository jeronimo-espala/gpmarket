import { useCallback, useState } from 'react';
import {
  ActivityIndicator,
  Platform,
  ScrollView,
  Share,
  StyleSheet,
  Text,
  View,
  useWindowDimensions,
} from 'react-native';
import { useFocusEffect, useLocalSearchParams, useRouter } from 'expo-router';
import { useSafeAreaInsets } from 'react-native-safe-area-context';
import * as Brightness from 'expo-brightness';
import QRCode from 'react-native-qrcode-svg';
import { Aluguel, alugueisApi } from '../../../api/alugueis';
import { Barraca, barracasApi } from '../../../api/barracas';
import { mensagemDe } from '../../../api/http';
import { Aviso } from '../../../components/Aviso';
import { Botao } from '../../../components/Botao';
import { Toldo } from '../../../components/Toldo';
import { reais } from '../../../lib/formato';
import { chaveParaMostrar, pixCopiaECola } from '../../../lib/pix';
import { abrirWhatsApp } from '../../../lib/whatsapp';
import { colors, fonts, size, space } from '../../../theme';

/**
 * Receber pelo Pix: QR com o valor para o cliente ler no app do banco, ou o Pix enviado
 * pelo WhatsApp (chave + copia e cola). O app não sabe se o pagamento caiu: o dono confere no banco.
 */
export default function PixAluguel() {
  const { id, receber, seguir } = useLocalSearchParams<{ id: string; receber?: '1'; seguir?: 'qr' }>();
  const router = useRouter();
  const insets = useSafeAreaInsets();
  const { width } = useWindowDimensions();
  const [aluguel, setAluguel] = useState<Aluguel | null>(null);
  const [barraca, setBarraca] = useState<Barraca | null>(null);
  const [erro, setErro] = useState<string | null>(null);
  const [confirmando, setConfirmando] = useState(false);

  // Brilho máximo para a câmera do cliente ler o QR no sol; ao sair, volta ao do sistema.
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

  // Recarrega ao voltar do cadastro da barraca (dono acabou de pôr a chave).
  useFocusEffect(
    useCallback(() => {
      let vivo = true;
      alugueisApi
        .obter(id)
        .then(async (a) => {
          const b = await barracasApi.obter(a.barracaId);
          if (!vivo) return;
          setAluguel(a);
          setBarraca(b);
          setErro(null);
        })
        .catch((e) => vivo && setErro(mensagemDe(e)));
      return () => {
        vivo = false;
      };
    }, [id]),
  );

  const valor = aluguel?.valorTotal ?? 0;
  const temChave = !!barraca?.pixTipoChave && !!barraca.pixChave;
  const codigo =
    aluguel && barraca && temChave && valor > 0
      ? pixCopiaECola({
          chave: barraca.pixChave!,
          valor,
          nome: barraca.nome,
          cidade: barraca.cidade,
          identificador: aluguel.codigoAcesso,
        })
      : null;

  const mensagem = () =>
    [
      `Olá! Seu aluguel na ${barraca!.nome} ficou em ${reais(valor)}.`,
      '',
      `Pix: ${chaveParaMostrar(barraca!.pixTipoChave!, barraca!.pixChave!)}`,
      '',
      'Ou use o Pix copia e cola:',
      codigo!,
    ].join('\n');

  const enviar = () => {
    if (!codigo) return;
    if (aluguel?.clienteTelefone) abrirWhatsApp(aluguel.clienteTelefone, mensagem()).catch(() => {});
    else Share.share({ message: mensagem() }).catch(() => {});
  };

  const modoReceber = receber === '1' && aluguel?.pagoEm === null;

  const seguirAdiante = () => {
    if (seguir === 'qr') router.replace({ pathname: '/aluguel/[id]/qr', params: { id } });
    else router.back();
  };

  const confirmar = async () => {
    setConfirmando(true);
    setErro(null);
    try {
      await alugueisApi.receber(id, 'pix');
      seguirAdiante();
    } catch (e) {
      setErro(mensagemDe(e));
    } finally {
      setConfirmando(false);
    }
  };

  const lado = Math.min(width - 96, 300);

  return (
    <View style={[styles.tela, { paddingBottom: insets.bottom + space.md }]}>
      <View style={{ paddingTop: insets.top, backgroundColor: colors.tinta }}>
        <Toldo faixa={34} altura={14} cores={[colors.tinta, colors.papel]} />
      </View>

      <ScrollView contentContainerStyle={styles.meio}>
        {!aluguel || !barraca ? (
          erro ? (
            <Aviso texto={erro} />
          ) : (
            <ActivityIndicator size="large" color={colors.tinta} />
          )
        ) : !temChave ? (
          <>
            <Text style={styles.titulo} accessibilityRole="header">
              {reais(valor)}
            </Text>
            {barraca.meuPapel === 'dono' ? (
              <>
                <Aviso tipo="info" texto="Cadastre a chave Pix da barraca para cobrar por aqui com QR ou WhatsApp." />
                <Botao
                  titulo="Cadastrar chave Pix"
                  variante="escuro"
                  onPress={() => router.push({ pathname: '/barraca/editar', params: { id: barraca.id } })}
                />
              </>
            ) : (
              <Aviso tipo="info" texto="Peça ao dono para cadastrar a chave Pix." />
            )}
          </>
        ) : !codigo ? (
          <>
            <Text style={styles.titulo}>{reais(valor)}</Text>
            <Text style={styles.texto}>Este aluguel ficou sem valor a cobrar.</Text>
          </>
        ) : (
          <>
            <Text style={styles.rotulo}>Pix de</Text>
            <Text style={styles.titulo} accessibilityRole="header">
              {reais(valor)}
            </Text>
            <Text style={styles.texto}>O cliente lê o QR no app do banco, na opção Pix.</Text>

            <View style={[styles.cartao, { width: lado + 40 }]}>
              <QRCode value={codigo} size={lado} color={colors.tinta} backgroundColor={colors.papel} ecl="M" />
            </View>

            <Text style={styles.chave}>Chave: {chaveParaMostrar(barraca.pixTipoChave!, barraca.pixChave!)}</Text>
            <Text style={styles.nota}>Confira no app do seu banco se o Pix caiu.</Text>
          </>
        )}
      </ScrollView>

      <View style={styles.rodape}>
        {codigo && (
          <Botao
            titulo={aluguel?.clienteTelefone ? 'Enviar Pix pelo WhatsApp' : 'Enviar Pix por mensagem'}
            variante="contorno"
            onPress={enviar}
          />
        )}
        {modoReceber ? (
          <>
            {erro && <Aviso texto={erro} />}
            <Botao
              titulo={`Recebi ${reais(valor)}`}
              variante="escuro"
              onPress={confirmar}
              carregando={confirmando}
            />
            <Botao titulo="Ainda não caiu" variante="contorno" onPress={seguirAdiante} desabilitado={confirmando} />
          </>
        ) : (
          <Botao titulo="Pronto" variante="escuro" onPress={() => router.back()} />
        )}
      </View>
    </View>
  );
}

const styles = StyleSheet.create({
  tela: { flex: 1, backgroundColor: colors.lona },
  meio: {
    flexGrow: 1,
    alignItems: 'center',
    justifyContent: 'center',
    padding: space.lg,
    gap: space.sm,
  },
  rotulo: {
    fontFamily: fonts.textoForte,
    fontSize: size.corpo,
    color: colors.tinta,
  },
  titulo: {
    fontFamily: fonts.numero,
    fontSize: 52,
    lineHeight: 58,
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
    marginBottom: space.sm,
  },
  cartao: {
    backgroundColor: colors.papel,
    borderRadius: 20,
    padding: 20,
    borderWidth: 3,
    borderColor: colors.tinta,
    alignItems: 'center',
  },
  chave: {
    fontFamily: fonts.textoForte,
    fontSize: size.corpo,
    color: colors.tinta,
    marginTop: space.sm,
    textAlign: 'center',
  },
  nota: {
    fontFamily: fonts.texto,
    fontSize: size.pequeno + 1,
    color: colors.tinta,
    textAlign: 'center',
  },
  rodape: { paddingHorizontal: space.md, gap: space.sm },
});
