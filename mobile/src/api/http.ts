import { API_URL } from '../config';

/** Erro da API com o status HTTP, para a tela tratar casos como 409 (conflito). */
export class ApiError extends Error {
  constructor(
    message: string,
    public readonly status: number,
  ) {
    super(message);
  }
}

export async function request<T>(path: string, init?: RequestInit): Promise<T> {
  let res: Response;
  try {
    res = await fetch(`${API_URL}${path}`, {
      ...init,
      headers: { 'Content-Type': 'application/json', ...init?.headers },
    });
  } catch {
    throw new ApiError('Sem conexão com o servidor. Confira a internet e tente de novo.', 0);
  }

  if (!res.ok) {
    let message = `Erro ${res.status}`;
    try {
      const body = await res.json();
      if (body?.errors) {
        message = Object.values(body.errors as Record<string, string[]>).flat().join('\n');
      } else if (body?.detail) {
        message = body.detail; // regra de negócio (Service → ProblemDetails)
      } else if (body?.title) {
        message = body.title;
      }
    } catch {
      // corpo vazio ou não-JSON
    }
    throw new ApiError(message, res.status);
  }

  return res.status === 204 ? (undefined as T) : ((await res.json()) as T);
}

export const mensagemDe = (e: unknown) => (e instanceof Error ? e.message : 'Algo deu errado.');
