import { request } from './http';

export type Modalidade = 'hora' | 'diaria' | 'periodo';

export type Preco = {
  id: string;
  barracaItemId: string;
  modalidade: Modalidade;
  duracaoHoras: number | null;
  valor: number;
  ativo: boolean;
};

export type Item = {
  id: string;
  barracaId: string;
  nome: string;
  quantidadeTotal: number;
  /** Soma das reposições de hoje (negativo = retirada). Estoque do dia = quantidadeTotal + reposicaoHoje. */
  reposicaoHoje: number;
  ativo: boolean;
  precos: Preco[];
};

export type ItemInput = { nome: string; quantidadeTotal: number; ativo: boolean };
export type PrecoInput = {
  modalidade: Modalidade;
  duracaoHoras: number | null;
  valor: number;
  ativo: boolean;
};

const json = (method: string, data: unknown): RequestInit => ({
  method,
  body: JSON.stringify(data),
});

export const itensApi = {
  listar: (barracaId: string) => request<Item[]>(`/api/barracas/${barracaId}/itens`),
  criar: (barracaId: string, data: ItemInput) =>
    request<Item>(`/api/barracas/${barracaId}/itens`, json('POST', data)),
  atualizar: (id: string, data: ItemInput) => request<Item>(`/api/itens/${id}`, json('PUT', data)),
  excluir: (id: string) => request<void>(`/api/itens/${id}`, { method: 'DELETE' }),
  /** Reposição que vale só para hoje: positivo repõe, negativo retira. Só o dono. */
  repor: (id: string, quantidade: number) =>
    request<Item>(`/api/itens/${id}/reposicoes`, json('POST', { quantidade })),

  criarPreco: (itemId: string, data: PrecoInput) =>
    request<Preco>(`/api/itens/${itemId}/precos`, json('POST', data)),
  atualizarPreco: (id: string, data: PrecoInput) =>
    request<Preco>(`/api/precos/${id}`, json('PUT', data)),
  excluirPreco: (id: string) => request<void>(`/api/precos/${id}`, { method: 'DELETE' }),
};
