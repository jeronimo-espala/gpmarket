import * as SecureStore from 'expo-secure-store';
import type { UsuarioLogado } from '../api/auth';

// Guarda o token e o usuário no cofre do celular, para abrir logado mesmo sem rede.
// Na web o SecureStore não existe: tudo falha em silêncio e a sessão dura só até fechar a aba.
const CHAVE_TOKEN = 'gpmarket.token';
const CHAVE_USUARIO = 'gpmarket.usuario';

export async function lerToken(): Promise<string | null> {
  try {
    return await SecureStore.getItemAsync(CHAVE_TOKEN);
  } catch {
    return null;
  }
}

export async function lerUsuario(): Promise<UsuarioLogado | null> {
  try {
    const json = await SecureStore.getItemAsync(CHAVE_USUARIO);
    return json ? (JSON.parse(json) as UsuarioLogado) : null;
  } catch {
    return null;
  }
}

export async function salvarToken(t: string): Promise<void> {
  try {
    await SecureStore.setItemAsync(CHAVE_TOKEN, t);
  } catch {
    // sem cofre (web): a sessão fica só em memória
  }
}

export async function salvarUsuario(u: UsuarioLogado): Promise<void> {
  try {
    await SecureStore.setItemAsync(CHAVE_USUARIO, JSON.stringify(u));
  } catch {
    // idem
  }
}

export async function apagarToken(): Promise<void> {
  await Promise.all([CHAVE_TOKEN, CHAVE_USUARIO].map((k) => SecureStore.deleteItemAsync(k).catch(() => {})));
}
