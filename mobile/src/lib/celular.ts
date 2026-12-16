/**
 * Se dá para abrir o WhatsApp com este número. Sem "+", é número do Brasil e precisa do DDD:
 * 10 ou 11 dígitos (fora os zeros da frente). Com "+", o código do país já vem junto.
 * As mesmas regras do numeroWhatsApp (whatsapp.ts), que só monta o número.
 */
export function celularCompleto(telefone: string): boolean {
  const digitos = telefone.replace(/\D/g, '');
  if (telefone.trim().startsWith('+')) return digitos.length >= 10 && digitos.length <= 15;
  const semZero = digitos.replace(/^0+/, '');
  return semZero.length === 10 || semZero.length === 11;
}
