// Identidade visual: lona de guarda-sol + tabela de preços pintada à mão.
// Contraste alto para ler no sol; alvos de toque grandes para usar com uma mão na areia.

export const colors = {
  tinta: '#0E2A47', // texto e superfícies fortes (azul petróleo)
  lona: '#FFC21A', // amarelo guarda-sol: ação principal e aluguel ativo
  sinal: '#D7261E', // vermelho de placa: excluir, cancelar, atraso
  areia: '#F3EEE4', // fundo das telas
  papel: '#FFFFFF', // fichas e formulários
  pago: '#1D7A52', // aluguel finalizado

  // derivados, sempre com contraste AA sobre areia/papel
  tintaSuave: '#4A5D73', // texto secundário (7:1 sobre papel)
  linha: '#D9D1C2', // divisórias e bordas de campo
  lonaEscura: '#8A6400', // texto amarelo legível sobre papel
  veu: 'rgba(14, 42, 71, 0.55)', // fundo atrás de painéis
};

// Barlow nasceu de placas de sinalização: legível de longe e ao sol.
// Condensed para números e títulos; normal para texto corrido.
export const fonts = {
  texto: 'Barlow_400Regular',
  textoMedio: 'Barlow_500Medium',
  textoForte: 'Barlow_600SemiBold',
  titulo: 'BarlowCondensed_700Bold',
  numero: 'BarlowCondensed_800ExtraBold',
};

// Escala tipográfica: 14 / 16 / 20 / 28 / 44 / 72
export const size = {
  pequeno: 14,
  corpo: 16,
  destaque: 20,
  titulo: 28,
  grande: 44,
  enorme: 72,
};

export const space = { xs: 4, sm: 8, md: 16, lg: 24, xl: 32 };

// Ação principal: 64dp; secundárias e steppers: 56dp; mínimo Android: 48dp.
export const toque = { principal: 64, secundario: 56, minimo: 48 };

export const raio = { campo: 10, botao: 14, folha: 24 };
