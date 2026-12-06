import { File, Paths } from "expo-file-system";
import { storageScope } from "./config";

// Cópias que abrem sem rede (a carteirinha no porão do pub). Somem junto com a sessão.
const NAMES = ["me", "card", "votes"] as const;
type Name = (typeof NAMES)[number];

const fileFor = (name: Name) =>
	new File(Paths.document, `galo${storageScope}-${name}.json`);

export function read<T>(name: Name): { data: T; savedAt: number } | undefined {
	try {
		const file = fileFor(name);
		return file.exists ? JSON.parse(file.textSync()) : undefined;
	} catch {
		// Cópia estragada é como não ter cópia.
		return undefined;
	}
}

export async function save<T>(name: Name, data: T) {
	try {
		const file = fileFor(name);
		if (!file.exists) file.create();
		await file.write(JSON.stringify({ data, savedAt: Date.now() }));
	} catch {
		// Sem espaço no aparelho: a tela segue com o que veio da rede.
	}
}

export function forget(...names: Name[]) {
	for (const name of names.length ? names : NAMES) {
		const file = fileFor(name);
		if (file.exists) file.delete();
	}
}

/**
 * Opções do `useQuery`: começa com a cópia guardada e busca de novo. Se a busca falhar, a cópia
 * continua na tela, com `dataUpdatedAt` dizendo de quando ela é.
 */
export const startingFromSaved = <T>(name: Name) => ({
	initialData: () => read<T>(name)?.data,
	initialDataUpdatedAt: () => read<T>(name)?.savedAt,
});
