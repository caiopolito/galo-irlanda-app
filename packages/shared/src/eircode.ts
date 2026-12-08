/** "d02x285" vira "D02 X285"; `null` enquanto não for um Eircode inteiro. */
export function fullEircode(value: string) {
	const code = value.replace(/\s/g, "").toUpperCase();
	return /^([A-Z]\d{2}|D6W)[0-9A-Z]{4}$/.test(code)
		? `${code.slice(0, 3)} ${code.slice(3)}`
		: null;
}
