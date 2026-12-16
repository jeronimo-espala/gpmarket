// Recado de uma tela para a próxima que abrir, ex.: o novo aluguel fecha e a barraca mostra
// "Cliente #07 criado". Fica na memória do app; quem lê, apaga.
let pendente: string | null = null;

export function deixarAviso(texto: string) {
  pendente = texto;
}

export function pegarAviso(): string | null {
  const t = pendente;
  pendente = null;
  return t;
}
