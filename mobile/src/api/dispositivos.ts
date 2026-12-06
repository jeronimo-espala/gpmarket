import { request } from './http';

export type Plataforma = 'android' | 'ios';

export const dispositivosApi = {
  /** Cria ou confirma o celular na barraca para receber as notificações dela. */
  registrar: (barracaId: string, tokenPush: string, plataforma: Plataforma) =>
    request<void>(`/api/barracas/${barracaId}/dispositivos`, {
      method: 'PUT',
      body: JSON.stringify({ tokenPush, plataforma }),
    }),
};
