import { useState } from 'react';
import { View } from 'react-native';
import Svg, { Path } from 'react-native-svg';
import { colors } from '../theme';

type Props = {
  /** Largura aproximada de cada faixa; ajustada para a lona fechar certinho nas bordas. */
  faixa?: number;
  /** Altura da parte reta, antes do recorte arredondado. */
  altura?: number;
  cores?: [string, string];
};

/**
 * Lona listrada com a barra recortada em meia-lua, como o babado de um guarda-sol.
 * É o elemento de identidade do app: aparece no topo da ficha de aluguel e na tela do QR.
 */
export function Toldo({ faixa = 28, altura = 18, cores = [colors.lona, colors.papel] }: Props) {
  const [largura, setLargura] = useState(0);
  const n = largura > 0 ? Math.max(2, Math.round(largura / faixa)) : 0;
  const w = n > 0 ? largura / n : 0;
  const r = w / 2;

  return (
    <View
      onLayout={(e) => setLargura(e.nativeEvent.layout.width)}
      style={{ height: altura + (r || faixa / 2) }}
      accessibilityElementsHidden
      importantForAccessibility="no-hide-descendants"
    >
      {n > 0 && (
        <Svg width={largura} height={altura + r}>
          {Array.from({ length: n }, (_, i) => {
            const x = i * w;
            return (
              <Path
                key={i}
                d={`M${x},0 H${x + w} V${altura} A${r},${r} 0 0 1 ${x},${altura} Z`}
                fill={cores[i % 2]}
              />
            );
          })}
        </Svg>
      )}
    </View>
  );
}
