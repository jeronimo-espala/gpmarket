import { request } from './http';
import type { Modalidade } from './itens';

export type FormaPagamento = 'pix' | 'dinheiro' | 'cartao';

export type StatusAluguel = 'ativo' | 'finalizado' | 'cancelado';

export type AluguelItem = {
  id: string;
  barracaItemId: string;
  nome: string;
  quantidade: number;
  modalidade: Modalidade;
  duracaoHoras: number | null;
  valorTabela: number;
  valorUnitario: number;
};

export type Aluguel = {
  id: string;
  barracaId: string;
  codigoAcesso: string;
  linkCliente: string;
  clienteNome: string | null;
  clienteTelefone: string | null;
  status: StatusAluguel;
  latitude: number | null;
  longitude: number | null;
  precisaoMetros: number | null;
  localizacaoOrigem: string | null;
  localizacaoEm: string | null;
  iniciadoEm: string;
  finalizadoEm: string | null;
  /** "Cliente #07": recomeça todo dia, por barraca. null nos aluguéis antigos. */
  numeroDoDia: number | null;
  /** Modo da barraca quando o aluguel nasceu: "lotada" ou "tranquila". */
  modo: string;
  /** O cliente pediu pela página do QR para encerrar: o tempo cobrado para aqui. */
  encerramentoSolicitadoEm: string | null;
  /** Valor cobrado (finalizado). */
  valorTotal: number | null;
  /** Ativo: quanto daria se encerrasse agora. Finalizado: o que a regra deu. */
  valorTotalCalculado: number | null;
  itens: AluguelItem[];
  formaPagamento: FormaPagamento | null;
  /** true: o dono cobra só ao encerrar. */
  pagarNoFim: boolean;
  /** Quando o dono confirmou "Recebi"; null enquanto não recebeu. */
  pagoEm: string | null;
  /** Só na criação: problemas que não bloquearam (ex.: pediu mais do que tinha livre). */
  avisos: string[];
};

export type OpcaoPreco = { id: string; modalidade: Modalidade; duracaoHoras: number | null; valor: number };

export type Disponibilidade = {
  barracaItemId: string;
  nome: string;
  quantidadeTotal: number;
  reposicaoHoje: number;
  quantidadeAlugada: number;
  quantidadeDisponivel: number;
  precos: OpcaoPreco[];
};

export type NovoAluguel = {
  clienteNome: string | null;
  clienteTelefone: string | null;
  itens: { precoId: string; quantidade: number; valorUnitario: number | null }[];
  pagarNoFim: boolean;
  formaPagamento: FormaPagamento | null;
  valorPago: number | null;
  recebido: boolean;
};

export const alugueisApi = {
  disponibilidade: (barracaId: string) =>
    request<Disponibilidade[]>(`/api/barracas/${barracaId}/disponibilidade`),
  listar: (barracaId: string, status?: StatusAluguel) =>
    request<Aluguel[]>(`/api/barracas/${barracaId}/alugueis${status ? `?status=${status}` : ''}`),
  /** Encerrados nos últimos 7 dias que o dono ainda não confirmou como recebidos. */
  encerradosAReceber: (barracaId: string) =>
    request<Aluguel[]>(`/api/barracas/${barracaId}/alugueis/a-receber`),
  obter: (id: string) => request<Aluguel>(`/api/alugueis/${id}`),
  criar: (barracaId: string, dados: NovoAluguel) =>
    request<Aluguel>(`/api/barracas/${barracaId}/alugueis`, { method: 'POST', body: JSON.stringify(dados) }),
  finalizar: (
    id: string,
    dados: { valorTotal: number | null; formaPagamento?: FormaPagamento | null; recebido?: boolean },
  ) =>
    request<Aluguel>(`/api/alugueis/${id}/finalizar`, {
      method: 'POST',
      body: JSON.stringify(dados),
    }),
  receber: (id: string, forma: FormaPagamento) =>
    request<Aluguel>(`/api/alugueis/${id}/recebido`, {
      method: 'POST',
      body: JSON.stringify({ formaPagamento: forma }),
    }),
  trocarForma: (id: string, forma: FormaPagamento) =>
    request<Aluguel>(`/api/alugueis/${id}/forma-pagamento`, {
      method: 'PUT',
      body: JSON.stringify({ formaPagamento: forma }),
    }),
  /** Celular do cliente, digitado na tela do Pix para mandar pelo WhatsApp. null apaga. */
  trocarTelefone: (id: string, telefone: string | null) =>
    request<Aluguel>(`/api/alugueis/${id}/cliente-telefone`, {
      method: 'PUT',
      body: JSON.stringify({ clienteTelefone: telefone }),
    }),
  cancelar: (id: string) => request<Aluguel>(`/api/alugueis/${id}/cancelar`, { method: 'POST' }),
  /** O cliente avisou pessoalmente que vai ficar mais: o tempo volta a contar desde o início. */
  desfazerPedidoEncerramento: (id: string) =>
    request<Aluguel>(`/api/alugueis/${id}/pedido-encerramento`, { method: 'DELETE' }),
};
