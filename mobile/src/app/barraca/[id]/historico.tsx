import { StyleSheet, Text, View } from 'react-native';
import { colors, fonts, size, space } from '../../../theme';

// Próxima etapa: aluguéis finalizados e cancelados.
export default function Historico() {
  return (
    <View style={styles.tela}>
      <Text style={styles.titulo}>Nenhum aluguel encerrado</Text>
      <Text style={styles.texto}>Aluguéis finalizados e cancelados ficam guardados aqui.</Text>
    </View>
  );
}

const styles = StyleSheet.create({
  tela: { flex: 1, padding: space.md + 4, paddingTop: space.lg },
  titulo: { fontFamily: fonts.titulo, fontSize: size.titulo, color: colors.tinta, marginBottom: space.sm },
  texto: { fontFamily: fonts.texto, fontSize: size.corpo + 1, lineHeight: 25, color: colors.tinta, maxWidth: 360 },
});
