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

// Endereço que não responde faz o fetch esperar indefinidamente: desiste e avisa.
const TEMPO_LIMITE_MS = 15000;

let token: string | null = null;
let naoAutorizado: (() => void) | null = null;

/** Token da sessão em memória, mandado em toda chamada. */
export const definirToken = (t: string | null) => {
  token = t;
};

/** Quem quiser saber quando o servidor recusa a sessão (401): a sessão acabou ou é inválida. */
export const aoNaoAutorizado = (fn: () => void) => {
  naoAutorizado = fn;
};

export async function request<T>(path: string, init?: RequestInit): Promise<T> {
  const controle = new AbortController();
  const timer = setTimeout(() => controle.abort(), TEMPO_LIMITE_MS);
  let res: Response;
  try {
    res = await fetch(`${API_URL}${path}`, {
      ...init,
      signal: controle.signal,
      headers: {
        'Content-Type': 'application/json',
        ...(token ? { Authorization: `Bearer ${token}` } : {}),
        ...init?.headers,
      },
    });
  } catch {
    // Em desenvolvimento, mostra o endereço: quase sempre o problema é a EXPO_PUBLIC_API_URL.
    const onde = __DEV__ ? `\n(${API_URL})` : '';
    throw new ApiError(`Sem conexão com o servidor. Confira a internet e tente de novo.${onde}`, 0);
  } finally {
    clearTimeout(timer);
  }

  if (res.status === 401) naoAutorizado?.();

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
