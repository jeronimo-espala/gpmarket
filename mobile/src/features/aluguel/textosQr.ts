/** Textos da tela do QR: com ou sem a localização do cliente (só no aluguel do modo tranquilo). */
export function textosQr(localizacao: boolean): { explicacao: string; mensagem: (link: string) => string } {
  if (localizacao) {
    return {
      explicacao:
        'Ele aponta a câmera do celular, abre o aluguel e envia a localização para você achar o guarda-sol.',
      mensagem: (link) =>
        `Oi! Aqui está o seu aluguel na praia 🏖️\n${link}\n\n` +
        `📍 Toque no link e envie sua localização, assim a gente te acha na areia.\n\n` +
        `👋 E quando for embora da praia, é só pedir pra encerrar na mesma página!`,
    };
  }
  return {
    explicacao: 'Ele aponta a câmera do celular e abre o aluguel. Quando for embora, pode pedir pra encerrar por lá.',
    mensagem: (link) =>
      `Oi! Aqui está o seu aluguel na praia 🏖️\n${link}\n\n` +
      `👋 Quando for embora da praia, é só pedir pra encerrar nessa página!`,
  };
}
