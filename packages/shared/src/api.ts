export interface Problem {
	title?: string;
	errors?: Record<string, string[]>;
}

/** Textos dos erros genéricos da API. Cada app passa os seus, no idioma da tela. */
export interface ApiErrorTexts {
	conflict(): string;
	forbidden(): string;
	fields(): string;
	generic(): string;
	network(): string;
}

let texts: ApiErrorTexts = {
	conflict: () => "Erro 409",
	forbidden: () => "Erro 403",
	fields: () => "Erro 400",
	generic: () => "Erro",
	network: () => "Erro de rede",
};

export function setApiErrorTexts(value: ApiErrorTexts) {
	texts = value;
}

/** Erro de chamada à API, com os erros de validação por campo (ProblemDetails). */
export class ApiError extends Error {
	constructor(
		readonly status: number,
		readonly problem: Problem = {},
	) {
		super(problem.title ?? `Erro ${status}`);
	}

	/** Primeira mensagem de um campo (nome em camelCase, como vem da API). */
	field(name: string) {
		return this.problem.errors?.[name]?.[0];
	}

	get summary() {
		if (this.status === 409) return this.problem.title ?? texts.conflict();
		if (this.status === 403) return texts.forbidden();
		if (this.problem.errors) return texts.fields();
		return this.problem.title ?? texts.generic();
	}
}

/** Mensagem para o aviso de uma ação que falhou. */
export function errorMessage(error: unknown) {
	if (!(error instanceof ApiError)) return texts.network();
	return Object.values(error.problem.errors ?? {})[0]?.[0] ?? error.summary;
}

/** Desembrulha a resposta do openapi-fetch: devolve `data` ou lança `ApiError`. */
export async function unwrap<T>(
	request: Promise<{ data?: T; error?: unknown; response: Response }>,
): Promise<T> {
	const { data, error, response } = await request;
	if (!response.ok)
		throw new ApiError(response.status, (error ?? {}) as Problem);
	return data as T;
}

/** URL de uma variante de foto (480, 1024 ou 2048 px). */
export function photoUrl(baseUrl: string, width: 480 | 1024 | 2048 = 480) {
	return `${baseUrl}${width}.webp`;
}
