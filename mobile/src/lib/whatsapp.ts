import { Linking } from 'react-native';

/**
 * Número no formato do wa.me: só dígitos, com o código do país. O telefone é digitado livre
 * no cadastro; sem "+", conta como número do Brasil (DDD + número, com ou sem 0 na frente).
 */
export function numeroWhatsApp(telefone: string): string {
  const digitos = telefone.replace(/\D/g, '');
  if (telefone.trim().startsWith('+')) return digitos;
  const semZero = digitos.replace(/^0+/, '');
  return semZero.length <= 11 ? `55${semZero}` : semZero;
}

/** Abre a conversa no WhatsApp (ou no navegador, se não tiver o app), com a mensagem pronta. */
export function abrirWhatsApp(telefone: string, mensagem?: string) {
  const texto = mensagem ? `?text=${encodeURIComponent(mensagem)}` : '';
  return Linking.openURL(`https://wa.me/${numeroWhatsApp(telefone)}${texto}`);
}
