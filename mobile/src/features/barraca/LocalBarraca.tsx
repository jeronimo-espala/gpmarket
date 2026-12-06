import { useState } from 'react';
import { Linking, Pressable, StyleSheet, Text, View } from 'react-native';
import * as Haptics from 'expo-haptics';
import * as Location from 'expo-location';
import { MaterialCommunityIcons } from '@expo/vector-icons';
import { Aviso } from '../../components/Aviso';
import { Botao } from '../../components/Botao';
import { colors, fonts, raio, size, space, toque } from '../../theme';
import { MapaPonto, Ponto } from './MapaPonto';

type Props = {
  ponto: Ponto | null;
  onChange: (p: Ponto | null) => void;
};

type Falha = { texto: string; configuracoes?: boolean };

// O GPS pode demorar para "achar" os satélites; passado isso, usa a última posição conhecida.
const ESPERA_GPS_MS = 20000;

async function lerPosicao(): Promise<Location.LocationObject | null> {
  const tempoEsgotado = new Promise<null>((r) => setTimeout(() => r(null), ESPERA_GPS_MS));
  const atual = await Promise.race([
    Location.getCurrentPositionAsync({ accuracy: Location.Accuracy.Highest }),
    tempoEsgotado,
  ]);
  return atual ?? (await Location.getLastKnownPositionAsync());
}

/**
 * Local da barraca pelo GPS do celular, conferido num mapa.
 * O dono só precisa estar na barraca e tocar no botão; se o ponto sair errado, arrasta o pino.
 */
export function LocalBarraca({ ponto, onChange }: Props) {
  const [buscando, setBuscando] = useState(false);
  const [falha, setFalha] = useState<Falha | null>(null);
  const [precisao, setPrecisao] = useState<number | null>(null);
  const [satelite, setSatelite] = useState(false);

  const usarLocalAtual = async () => {
    setFalha(null);
    setBuscando(true);
    try {
      const permissao = await Location.requestForegroundPermissionsAsync();
      if (permissao.status !== 'granted') {
        setFalha(
          permissao.canAskAgain
            ? { texto: 'Sem permissão de localização, não dá para marcar o ponto. Toque de novo e escolha Permitir.' }
            : {
                texto: 'A localização está bloqueada para o GpMarket. Libere em Configurações > Permissões > Localização.',
                configuracoes: true,
              },
        );
        return;
      }

      const posicao = await lerPosicao();
      if (!posicao) {
        setFalha({ texto: 'O GPS não respondeu. Vá para um lugar aberto e tente de novo.' });
        return;
      }
      const { latitude, longitude, accuracy } = posicao.coords;
      setPrecisao(accuracy ?? null);
      onChange({ latitude, longitude });
      Haptics.performAndroidHapticsAsync(Haptics.AndroidHaptics.Confirm).catch(() => {});
    } catch {
      // getCurrentPositionAsync falha quando a localização do celular está desligada
      setFalha({ texto: 'A localização do celular está desligada. Ligue no painel de atalhos e tente de novo.' });
    } finally {
      setBuscando(false);
    }
  };

  const mover = (p: Ponto) => {
    setPrecisao(null); // ajustado à mão: a precisão do GPS não vale mais
    onChange(p);
  };

  return (
    <View style={styles.bloco}>
      <Text style={styles.rotulo}>Local da barraca (opcional)</Text>

      {falha && (
        <View>
          <Aviso texto={falha.texto} />
          {falha.configuracoes && (
            <Botao titulo="Abrir configurações" variante="contorno" onPress={() => Linking.openSettings()} />
          )}
        </View>
      )}

      {ponto ? (
        <>
          <View style={styles.mapa}>
            <MapaPonto ponto={ponto} satelite={satelite} onMover={mover} />
            <Pressable
              onPress={() => setSatelite((s) => !s)}
              hitSlop={6}
              style={styles.camada}
              accessibilityRole="switch"
              accessibilityState={{ checked: satelite }}
              accessibilityLabel="Ver satélite"
            >
              <MaterialCommunityIcons name={satelite ? 'map-outline' : 'satellite-variant'} size={20} color={colors.tinta} />
              <Text style={styles.camadaTexto}>{satelite ? 'Mapa' : 'Satélite'}</Text>
            </Pressable>
          </View>
          <Text style={styles.legenda}>
            {precisao != null ? `Precisão do GPS: cerca de ${Math.max(1, Math.round(precisao))} m. ` : ''}
            Se o pino não estiver em cima da barraca, arraste ou toque no lugar certo.
          </Text>
          <View style={styles.acoes}>
            <View style={{ flex: 1 }}>
              <Botao titulo="Pegar de novo" variante="contorno" onPress={usarLocalAtual} carregando={buscando} />
            </View>
            <Pressable
              onPress={() => {
                setPrecisao(null);
                onChange(null);
              }}
              style={styles.remover}
              accessibilityRole="button"
            >
              <Text style={styles.removerTexto}>Remover</Text>
            </Pressable>
          </View>
        </>
      ) : (
        <View style={styles.vazio}>
          <MaterialCommunityIcons name="map-marker-radius" size={32} color={colors.tinta} />
          <Text style={styles.vazioTexto}>
            Esteja na barraca e toque no botão: o celular marca o ponto exato e mostra no mapa para você conferir.
          </Text>
          <Botao
            titulo={buscando ? 'Procurando o GPS...' : 'Usar minha localização atual'}
            variante="escuro"
            onPress={usarLocalAtual}
            carregando={buscando}
          />
        </View>
      )}
    </View>
  );
}

const styles = StyleSheet.create({
  bloco: { marginBottom: 18 },
  rotulo: { fontFamily: fonts.textoForte, fontSize: size.pequeno, color: colors.tinta, marginBottom: 6 },
  vazio: {
    backgroundColor: colors.papel,
    borderRadius: raio.campo,
    borderWidth: 1.5,
    borderStyle: 'dashed',
    borderColor: colors.tintaSuave,
    padding: space.md,
    gap: 12,
  },
  vazioTexto: { fontFamily: fonts.texto, fontSize: size.corpo, lineHeight: 23, color: colors.tinta },
  mapa: {
    height: 240,
    borderRadius: raio.campo,
    overflow: 'hidden',
    borderWidth: 2,
    borderColor: colors.tinta,
    backgroundColor: colors.linha,
  },
  camada: {
    position: 'absolute',
    top: space.sm,
    left: space.sm,
    flexDirection: 'row',
    alignItems: 'center',
    gap: 6,
    minHeight: toque.minimo - 8,
    paddingHorizontal: 12,
    borderRadius: 20,
    backgroundColor: colors.papel,
    borderWidth: 1.5,
    borderColor: colors.tinta,
  },
  camadaTexto: { fontFamily: fonts.textoForte, fontSize: size.pequeno, color: colors.tinta },
  legenda: {
    fontFamily: fonts.texto,
    fontSize: size.pequeno,
    lineHeight: 20,
    color: colors.tintaSuave,
    marginTop: space.sm,
    marginBottom: space.sm,
  },
  acoes: { flexDirection: 'row', alignItems: 'center', gap: space.sm },
  remover: { minHeight: toque.minimo, justifyContent: 'center', paddingHorizontal: space.md },
  removerTexto: { fontFamily: fonts.textoForte, fontSize: size.corpo, color: colors.sinal },
});
