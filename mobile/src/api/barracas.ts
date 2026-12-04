import { API_URL } from '../config';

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

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  const res = await fetch(`${API_URL}${path}`, {
    ...init,
    headers: { 'Content-Type': 'application/json', ...init?.headers },
  });

  if (!res.ok) {
    let message = `Erro ${res.status}`;
    try {
      const body = await res.json();
      if (body?.errors) {
        message = Object.values(body.errors as Record<string, string[]>).flat().join('\n');
      } else if (body?.title) {
        message = body.title;
      }
    } catch {
      // corpo vazio ou não-JSON
    }
    throw new Error(message);
  }

  return res.status === 204 ? (undefined as T) : ((await res.json()) as T);
}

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
