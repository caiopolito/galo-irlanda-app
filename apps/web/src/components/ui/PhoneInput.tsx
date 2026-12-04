import { type ChangeEvent, useEffect, useMemo, useRef, useState } from "react";
import { cx } from "#/lib/cx";
import {
	type CountryCode,
	countryOptions,
	joinPhone,
	onlyDigits,
	type PhoneParts,
	phoneProblem,
	splitPhone,
} from "#/lib/phone";
import { m } from "#/paraglide/messages.js";
import styles from "./PhoneInput.module.css";

interface PhoneInputProps {
	id: string;
	/** Telefone inicial; depois o campo cuida de si. */
	value: string;
	/** Recebe o número no formato internacional, ou vazio. */
	onChange: (value: string) => void;
	required?: boolean;
	invalid?: boolean;
	/** Classes dos campos do formulário em volta. */
	inputClassName: string;
	selectClassName: string;
}

/** Código do país numa lista e o número só com dígitos, conferido pelo tamanho de cada país. */
export function PhoneInput({
	id,
	value,
	onChange,
	required,
	invalid,
	inputClassName,
	selectClassName,
}: PhoneInputProps) {
	const [parts, setParts] = useState(() => splitPhone(value));
	const [touched, setTouched] = useState(false);
	const input = useRef<HTMLInputElement>(null);
	const options = useMemo(countryOptions, []);
	const problem = phoneProblem(parts);

	// Com isso o próprio formulário não envia um número do tamanho errado.
	useEffect(() => input.current?.setCustomValidity(problem ?? ""), [problem]);

	const update = (next: PhoneParts) => {
		setParts(next);
		onChange(joinPhone(next));
	};
	const type = (event: ChangeEvent<HTMLInputElement>) => {
		const raw = event.target.value;
		// Colado ou preenchido pelo navegador já com o código do país.
		if (raw.trim().startsWith("+") && onlyDigits(raw).length > 6)
			update(splitPhone(raw));
		else update({ ...parts, digits: onlyDigits(raw).slice(0, 17) });
	};

	return (
		<>
			<div className={styles.row}>
				<select
					aria-label={m.country_code()}
					autoComplete="tel-country-code"
					className={cx(selectClassName, styles.country)}
					value={parts.country}
					onChange={(e) =>
						update({ ...parts, country: e.target.value as CountryCode })
					}
				>
					{[options.pinned, options.others].map((group, index) => (
						<optgroup
							key={index === 0 ? "pinned" : "others"}
							label={index === 0 ? m.most_used() : m.all_countries()}
						>
							{group.map((option) => (
								<option
									key={option.country}
									value={option.country}
									title={option.name}
								>
									{option.label}
								</option>
							))}
						</optgroup>
					))}
				</select>
				<input
					ref={input}
					id={id}
					type="tel"
					inputMode="numeric"
					autoComplete="tel-national"
					required={required}
					aria-invalid={invalid || (touched && problem !== null) || undefined}
					className={cx(inputClassName, styles.number)}
					value={parts.digits}
					onChange={type}
					onBlur={() => setTouched(true)}
				/>
			</div>
			{touched && problem && (
				<span className={styles.problem} role="alert">
					{problem}
				</span>
			)}
		</>
	);
}
