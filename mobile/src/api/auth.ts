import { request } from './http';

export type UsuarioLogado = {
  id: string;
  nome: string;
  usuario: string;
  papel: 'admin' | 'dono' | 'ajudante';
};

export const authApi = {
  entrar: (usuario: string, senha: string) =>
    request<{ token: string; usuario: UsuarioLogado }>('/api/auth/login', {
      method: 'POST',
      body: JSON.stringify({ usuario, senha }),
    }),
  eu: () => request<UsuarioLogado>('/api/auth/eu'),
  /** Remove os pushes deste celular e encerra a sessão no servidor. */
  sair: (tokenPush?: string) =>
    request<void>('/api/auth/logout', {
      method: 'POST',
      body: JSON.stringify({ tokenPush: tokenPush ?? null }),
    }),
  trocarSenha: (senhaAtual: string, novaSenha: string) =>
    request<void>('/api/auth/senha', {
      method: 'PUT',
      body: JSON.stringify({ senhaAtual, novaSenha }),
    }),
};
