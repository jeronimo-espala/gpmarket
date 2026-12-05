import { StyleSheet, Text, View } from 'react-native';
import { Link } from 'expo-router';
import { useBarraca } from '../../../features/barraca/BarracaContext';
import { colors, fonts, size, space } from '../../../theme';

// Próxima etapa: fichas dos aluguéis ativos e o botão "Novo aluguel".
export default function NaRua() {
  const barraca = useBarraca();
  return (
    <View style={styles.tela}>
      <View style={styles.corpo}>
        <Text style={styles.titulo}>Nada na rua agora</Text>
        <Text style={styles.texto}>
          Os aluguéis ativos vão aparecer aqui, com o tempo correndo e o valor até o momento.
        </Text>
        <Text style={styles.texto}>
          Enquanto isso, confira a{' '}
          <Link href={{ pathname: '/barraca/[id]/tabela', params: { id: barraca.id } }} style={styles.link}>
            tabela de preços
          </Link>
          .
        </Text>
      </View>
    </View>
  );
}

const styles = StyleSheet.create({
  tela: { flex: 1, paddingHorizontal: space.md + 4 },
  corpo: { paddingTop: space.lg, maxWidth: 360 },
  titulo: { fontFamily: fonts.titulo, fontSize: size.titulo, color: colors.tinta, marginBottom: space.sm },
  texto: { fontFamily: fonts.texto, fontSize: size.corpo + 1, lineHeight: 25, color: colors.tinta, marginBottom: space.sm },
  link: { fontFamily: fonts.textoForte, textDecorationLine: 'underline', color: colors.tinta },
});
