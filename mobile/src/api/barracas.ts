import { request } from './http';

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
  ativa: boolean;
  criadoEm: string;
  atualizadoEm: string;
};

export type BarracaInput = Omit<Barraca, 'id' | 'criadoEm' | 'atualizadoEm'>;

export const barracasApi = {
  listar: (busca?: string) =>
    request<Barraca[]>(`/api/barracas${busca ? `?busca=${encodeURIComponent(busca)}` : ''}`),
  obter: (id: string) => request<Barraca>(`/api/barracas/${id}`),
  criar: (data: BarracaInput) =>
    request<Barraca>('/api/barracas', { method: 'POST', body: JSON.stringify(data) }),
  atualizar: (id: string, data: BarracaInput) =>
    request<Barraca>(`/api/barracas/${id}`, { method: 'PUT', body: JSON.stringify(data) }),
  excluir: (id: string) => request<void>(`/api/barracas/${id}`, { method: 'DELETE' }),
};
