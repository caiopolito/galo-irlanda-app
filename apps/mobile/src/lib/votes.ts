import { read, save } from "./offline";

type Votes = Record<string, string>;

/**
 * Em votação secreta a API não sabe o voto: lembramos só neste aparelho para mostrar o "✓ seu voto".
 * Some junto com a sessão (offline.ts).
 */
export const savedVote = (pollId: string) =>
	read<Votes>("votes")?.data[pollId] ?? null;

export const rememberVote = (pollId: string, optionId: string) =>
	save<Votes>("votes", { ...read<Votes>("votes")?.data, [pollId]: optionId });
