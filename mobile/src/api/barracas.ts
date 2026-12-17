import { request } from './http';
import type { TipoChavePix } from '../lib/pix';
import type { ModoPraia } from '../lib/modoPraia';

export type Barraca = {
  id: string;
  nome: string;
  descricao: string | null;
  telefone: string | null;
  praia: string;
  cidade: string;
  estado: string;
  latitude: number | null;
  longitude: number | null;
  /** Chave Pix para cobrar com QR/copia e cola. Vem no formato do Pix (ex.: +5521999998888). */
  pixTipoChave: TipoChavePix | null;
  pixChave: string | null;
  ativa: boolean;
  /** Se o cliente envia a localização pelo link do aluguel. Só o admin muda. */
  /** "lotada" ou "tranquila"; use modoDe() para ler. */
  modo: string;
  criadoEm: string;
  atualizadoEm: string;
  /** Papel de quem está logado nesta barraca. */
  meuPapel: 'dono' | 'ajudante';
};

export type BarracaInput = Omit<Barraca, 'id' | 'criadoEm' | 'atualizadoEm' | 'meuPapel' | 'modo'>;

export const barracasApi = {
  listar: (busca?: string) =>
    request<Barraca[]>(`/api/barracas${busca ? `?busca=${encodeURIComponent(busca)}` : ''}`),
  obter: (id: string) => request<Barraca>(`/api/barracas/${id}`),
  atualizar: (id: string, data: BarracaInput) =>
    request<Barraca>(`/api/barracas/${id}`, { method: 'PUT', body: JSON.stringify(data) }),
  trocarModo: (id: string, modo: ModoPraia) =>
    request<Barraca>(`/api/barracas/${id}/modo`, { method: 'PUT', body: JSON.stringify({ modo }) }),
};
