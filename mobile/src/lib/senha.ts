export const REGRA_SENHA =
  'Use 12 caracteres ou mais, com letra maiúscula, letra minúscula, número e caractere especial.';

/**
 * Mesmas regras de Senhas.Problema, no backend. Só avisa antes de ir à rede: quem decide é a API.
 * Devolve o que está errado, ou null se a senha serve.
 */
export function problemaSenha(senha: string, login: string): string | null {
  if (senha.length < 12) return 'A senha precisa de pelo menos 12 caracteres.';
  if (senha.length > 128) return 'A senha pode ter no máximo 128 caracteres.';
  if (!/\p{Lu}/u.test(senha)) return 'A senha precisa de pelo menos uma letra maiúscula.';
  if (!/\p{Ll}/u.test(senha)) return 'A senha precisa de pelo menos uma letra minúscula.';
  if (!/\p{Nd}/u.test(senha)) return 'A senha precisa de pelo menos um número.';
  if (!/[^\p{L}\p{Nd}\s]/u.test(senha)) return 'A senha precisa de pelo menos um caractere especial.';
  const l = login.trim();
  if (l && senha.toLowerCase().includes(l.toLowerCase())) return 'A senha não pode conter o login.';
  return null;
}
