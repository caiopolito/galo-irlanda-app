export type ToastTone = "success" | "error" | "info";

export interface Toast {
	id: number;
	tone: ToastTone;
	message: string;
}

/** Quanto tempo cada aviso fica na tela. Erro fica mais, para dar tempo de ler. */
export const TOAST_DURATION: Record<ToastTone, number> = {
	success: 4000,
	info: 4000,
	error: 8000,
};

const MAX_VISIBLE = 3;

let toasts: readonly Toast[] = [];
let nextId = 1;
const listeners = new Set<() => void>();
const timers = new Map<number, ReturnType<typeof setTimeout>>();

function publish(next: readonly Toast[]) {
	for (const old of toasts) {
		if (!next.includes(old)) {
			clearTimeout(timers.get(old.id));
			timers.delete(old.id);
		}
	}
	toasts = next;
	for (const listener of listeners) listener();
}

export function dismissToast(id: number) {
	publish(toasts.filter((t) => t.id !== id));
}

/** Mostra um aviso. Repetir a mesma mensagem renova o aviso em vez de empilhar. */
export function showToast(tone: ToastTone, message: string) {
	const id = nextId++;
	const others = toasts.filter((t) => t.message !== message);
	publish([...others, { id, tone, message }].slice(-MAX_VISIBLE));
	timers.set(
		id,
		setTimeout(() => dismissToast(id), TOAST_DURATION[tone]),
	);
	return id;
}

export function subscribeToasts(listener: () => void) {
	listeners.add(listener);
	return () => {
		listeners.delete(listener);
	};
}

export const getToasts = () => toasts;

export const clearToasts = () => publish([]);
