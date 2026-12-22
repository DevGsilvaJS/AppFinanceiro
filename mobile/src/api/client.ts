import { apiUrl } from '../config';

type ProblemDetails = {
  title?: string;
  detail?: string;
  errors?: Record<string, string[]>;
};

export class ApiError extends Error {
  readonly status: number;

  constructor(message: string, status: number) {
    super(message);
    this.name = 'ApiError';
    this.status = status;
  }
}

function networkHelp() {
  return `Não foi possível alcançar ${apiUrl}. Celular e PC na mesma Wi‑Fi, API rodando (porta 5080) e Metro reiniciado com npx expo start --clear após mudar o .env.`;
}

function isNetworkFailure(message: string) {
  return /network request failed|failed to fetch|fetch failed|timed out|could not connect|econnrefused|host/i.test(
    message,
  );
}

export function errorMessage(error: unknown) {
  if (error instanceof ApiError) return error.message;
  if (error instanceof SyntaxError) {
    return `Resposta inválida da API em ${apiUrl}. Confira se a URL do .env aponta para a API local.`;
  }
  if (error instanceof TypeError) {
    return networkHelp();
  }
  if (error instanceof Error && error.message.trim()) {
    if (isNetworkFailure(error.message)) return networkHelp();
    if (/securestore|secure store|keychain/i.test(error.message)) {
      return 'Não foi possível gravar a sessão no aparelho. Tente fechar e abrir o Expo Go de novo.';
    }
    return error.message;
  }
  return 'Ocorreu um erro inesperado. Reinicie o Expo Go e confira se a API local está no ar.';
}

function problemMessage(problem: ProblemDetails | null, status: number) {
  const fieldMessages = problem?.errors ? Object.values(problem.errors).flat().filter(Boolean) : [];
  if (fieldMessages.length > 0) return fieldMessages.join('\n');
  if (problem?.detail) return problem.detail;
  if (problem?.title) return problem.title;
  return `A API respondeu com o status ${status}.`;
}

let accessToken: string | null = null;
let onUnauthorized: (() => void) | null = null;

export function setAccessToken(token: string | null) {
  accessToken = token;
}

export function setUnauthorizedHandler(handler: () => void) {
  onUnauthorized = handler;
}

export async function request<T>(path: string, init?: RequestInit): Promise<T> {
  let response: Response;
  try {
    response = await fetch(`${apiUrl}${path}`, {
      ...init,
      headers: {
        Accept: 'application/json',
        'Content-Type': 'application/json',
        ...(accessToken ? { Authorization: `Bearer ${accessToken}` } : {}),
        ...init?.headers,
      },
    });
  } catch (error) {
    if (error instanceof TypeError) throw error;
    if (error instanceof Error) throw error;
    throw new TypeError(networkHelp());
  }

  if (!response.ok) {
    if (response.status === 401 && accessToken && !path.startsWith('/api/auth/')) {
      onUnauthorized?.();
    }
    const problem = (await response.json().catch(() => null)) as ProblemDetails | null;
    throw new ApiError(problemMessage(problem, response.status), response.status);
  }

  if (response.status === 204) return undefined as T;

  try {
    return (await response.json()) as T;
  } catch {
    throw new SyntaxError(`Resposta inválida de ${apiUrl}${path}`);
  }
}
