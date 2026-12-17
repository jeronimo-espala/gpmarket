import { useCallback, useState } from 'react';
import {
  ActivityIndicator,
  KeyboardAvoidingView,
  Platform,
  ScrollView,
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
import { Campo } from '../../../components/Campo';
import { Toldo } from '../../../components/Toldo';
import { reais } from '../../../lib/formato';
import { nomeDoAluguel } from '../../../lib/nomeAluguel';
import { celularCompleto } from '../../../lib/celular';
import { mensagemPixWhatsApp, modoDe } from '../../../lib/modoPraia';
import { chaveParaMostrar, pixCopiaECola } from '../../../lib/pix';
import { abrirWhatsApp } from '../../../lib/whatsapp';
import { colors, fonts, size, space } from '../../../theme';

/**
 * Receber pelo Pix: QR com o valor para o cliente ler no app do banco, ou o Pix enviado
 * pelo WhatsApp (chave + copia e cola) para o celular que o dono digita aqui mesmo.
 * O app não sabe se o pagamento caiu: o dono confere no banco.
 */
export default function PixAluguel() {
  const { id, receber } = useLocalSearchParams<{ id: string; receber?: '1' }>();
  const router = useRouter();
  const insets = useSafeAreaInsets();
  const { width } = useWindowDimensions();
  const [aluguel, setAluguel] = useState<Aluguel | null>(null);
  const [barraca, setBarraca] = useState<Barraca | null>(null);
  const [erro, setErro] = useState<string | null>(null);
  const [confirmando, setConfirmando] = useState(false);
  // Enviar pelo WhatsApp: o QR dá lugar ao campo do celular do cliente.
  const [digitando, setDigitando] = useState(false);
  const [celular, setCelular] = useState('');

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
    mensagemPixWhatsApp({
      barracaNome: barraca!.nome,
      valor,
      chave: chaveParaMostrar(barraca!.pixTipoChave!, barraca!.pixChave!),
      codigo: codigo!,
      link: modoDe(aluguel?.modo) === 'tranquila' ? aluguel?.linkCliente : null,
    });

  const comecarEnvio = () => {
    setCelular(aluguel?.clienteTelefone ?? '');
    setDigitando(true);
  };

  const celularValido = celularCompleto(celular);
  // Só reclama depois que o dono digitou o bastante para ser um número sem DDD.
  const faltaDdd = !celularValido && celular.replace(/\D/g, '').length >= 8;

  const abrirConversa = () => {
    if (!codigo || !celularValido) return;
    const numero = celular.trim();
    abrirWhatsApp(numero, mensagem()).catch(() => {});
    setDigitando(false);
    // Guarda o número no aluguel (ligar ou mandar de novo depois). Se falhar, o WhatsApp já abriu.
    if (numero !== aluguel?.clienteTelefone)
      alugueisApi
        .trocarTelefone(id, numero)
        .then(setAluguel)
        .catch(() => {});
  };

  const modoReceber = receber === '1' && aluguel?.pagoEm === null;

  const seguirAdiante = () => router.back();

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
    <KeyboardAvoidingView
      behavior={Platform.OS === 'ios' ? 'padding' : undefined}
      style={[styles.tela, { paddingBottom: insets.bottom + space.md }]}
    >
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
        ) : digitando ? (
          <>
            <Text style={styles.cliente}>{nomeDoAluguel(aluguel)}</Text>
            <Text style={styles.titulo}>{reais(valor)}</Text>
            <Text style={styles.texto}>O WhatsApp abre com a chave e o Pix copia e cola para o cliente pagar.</Text>
            <View style={styles.campo}>
              <Campo
                rotulo="Celular do cliente"
                placeholder="(21) 99999-0000"
                value={celular}
                onChangeText={setCelular}
                keyboardType="phone-pad"
                maxLength={20}
                autoFocus
                grande
                erro={faltaDdd}
                ajuda={faltaDdd ? 'Coloque o DDD, ex.: (21) 99999-0000.' : undefined}
              />
            </View>
          </>
        ) : (
          <>
            <Text style={styles.cliente}>{nomeDoAluguel(aluguel)}</Text>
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
        {digitando ? (
          <>
            <Botao titulo="Abrir WhatsApp" variante="escuro" onPress={abrirConversa} desabilitado={!celularValido} />
            <Botao titulo="Voltar ao QR" variante="contorno" onPress={() => setDigitando(false)} />
          </>
        ) : (
          codigo && <Botao titulo="Enviar pelo WhatsApp" variante="contorno" onPress={comecarEnvio} />
        )}
        {digitando ? null : modoReceber ? (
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
          <Botao titulo="Pronto" variante="escuro" onPress={seguirAdiante} />
        )}
      </View>
    </KeyboardAvoidingView>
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
  cliente: {
    fontFamily: fonts.numero,
    fontSize: 30,
    color: colors.tinta,
    textAlign: 'center',
  },
  campo: { alignSelf: 'stretch' },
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
