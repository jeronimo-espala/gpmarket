/**
 * Pix "copia e cola" (BR Code estático do Banco Central) com valor. O mesmo texto vira o QR.
 * Gerado no celular, sem serviço externo. O app não confirma o pagamento: o dono vê no banco.
 *
 * Formato: campos ID(2) + tamanho(2) + valor, e no fim um CRC16 de tudo.
 * Manual: "Manual de Padrões para Iniciação do Pix", BR Code / EMV-MPM.
 */

export type TipoChavePix = 'cpf' | 'cnpj' | 'email' | 'telefone' | 'aleatoria';

export const TIPOS_CHAVE: { valor: TipoChavePix; rotulo: string }[] = [
  { valor: 'cpf', rotulo: 'CPF' },
  { valor: 'cnpj', rotulo: 'CNPJ' },
  { valor: 'telefone', rotulo: 'Celular' },
  { valor: 'email', rotulo: 'E-mail' },
  { valor: 'aleatoria', rotulo: 'Aleatória' },
];

type DadosPix = {
  /** Já no formato do Pix (o backend normaliza ao salvar a barraca). */
  chave: string;
  valor: number;
  /** Nome e cidade de quem recebe: o banco do cliente mostra o nome cadastrado na chave. */
  nome: string;
  cidade: string;
  /** Identificador que aparece no extrato de alguns bancos (até 25 letras/números). */
  identificador?: string;
};

export function pixCopiaECola({ chave, valor, nome, cidade, identificador }: DadosPix): string {
  const conta = campo('00', 'br.gov.bcb.pix') + campo('01', chave);
  const txid = (identificador ?? '').replace(/[^A-Za-z0-9]/g, '').slice(0, 25) || '***';
  const semCrc =
    campo('00', '01') +
    campo('26', conta) +
    campo('52', '0000') +
    campo('53', '986') + // real
    campo('54', valor.toFixed(2)) +
    campo('58', 'BR') +
    campo('59', textoSimples(nome, 25) || 'RECEBEDOR') +
    campo('60', textoSimples(cidade, 15) || 'BRASIL') +
    campo('62', campo('05', txid)) +
    '6304';
  return semCrc + crc16(semCrc);
}

/** Chave para o cliente ler: CPF e celular com pontuação. */
export function chaveParaMostrar(tipo: TipoChavePix, chave: string): string {
  if (tipo === 'cpf' && /^\d{11}$/.test(chave)) return chave.replace(/(\d{3})(\d{3})(\d{3})(\d{2})/, '$1.$2.$3-$4');
  if (tipo === 'cnpj' && /^\d{14}$/.test(chave))
    return chave.replace(/(\d{2})(\d{3})(\d{3})(\d{4})(\d{2})/, '$1.$2.$3/$4-$5');
  const tel = /^\+55(\d{2})(\d{4,5})(\d{4})$/.exec(chave);
  if (tipo === 'telefone' && tel) return `(${tel[1]}) ${tel[2]}-${tel[3]}`;
  return chave;
}

function campo(id: string, valor: string): string {
  return id + String(valor.length).padStart(2, '0') + valor;
}

// Nome e cidade só aceitam ASCII: tira acento e o que sobrar de estranho.
function textoSimples(texto: string, max: number): string {
  return texto
    .normalize('NFD')
    .replace(/[̀-ͯ]/g, '')
    .replace(/[^A-Za-z0-9 ]/g, ' ')
    .replace(/\s+/g, ' ')
    .trim()
    .toUpperCase()
    .slice(0, max)
    .trim();
}

// CRC16-CCITT-FALSE (polinômio 0x1021, início 0xFFFF), em 4 dígitos hexa maiúsculos.
function crc16(texto: string): string {
  let crc = 0xffff;
  for (let i = 0; i < texto.length; i++) {
    crc ^= texto.charCodeAt(i) << 8;
    for (let b = 0; b < 8; b++) crc = crc & 0x8000 ? ((crc << 1) ^ 0x1021) & 0xffff : (crc << 1) & 0xffff;
  }
  return crc.toString(16).toUpperCase().padStart(4, '0');
}
