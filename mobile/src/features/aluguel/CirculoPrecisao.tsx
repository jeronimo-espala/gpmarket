import { Circle } from 'react-native-maps';
import type { Ponto } from '../../lib/geo';
import { colors } from '../../theme';

/**
 * Área onde o cliente pode estar: o GPS erra alguns metros, e na areia os guarda-sóis ficam a 4 ou 5 m um do outro.
 * Mostra ao atendente que o pino leva à área, e que ali ele confirma pelo nome.
 */
export function CirculoPrecisao({ centro, precisao }: { centro: Ponto; precisao: number | null }) {
  if (precisao == null || precisao <= 0) return null;
  return (
    <Circle
      center={centro}
      radius={precisao}
      strokeColor={colors.lonaEscura}
      strokeWidth={2}
      fillColor="rgba(255, 194, 26, 0.25)"
    />
  );
}
