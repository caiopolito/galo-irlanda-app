import { m } from "#/paraglide/messages.js";
import styles from "./feedback.module.css";

const WIDTHS = ["72%", "100%", "56%", "88%"];

const keys = (count: number) => Array.from({ length: count }, (_, i) => i);

/** Barras no lugar do conteúdo que ainda está chegando. */
export function Skeleton({ lines = 3 }: { lines?: number }) {
	return (
		<output className={styles.skeleton}>
			<span className="sr-only">{m.loading()}</span>
			{keys(lines).map((i) => (
				<span
					key={i}
					className={styles.bar}
					style={{ width: WIDTHS[i % WIDTHS.length] }}
				/>
			))}
		</output>
	);
}

/** Linhas de tabela enquanto a lista carrega. Vai dentro do <tbody>. */
export function SkeletonRows({
	columns,
	rows = 5,
}: {
	columns: number;
	rows?: number;
}) {
	return keys(rows).map((row) => (
		<tr key={row}>
			{keys(columns).map((column) => (
				<td key={column}>
					{row === 0 && column === 0 && (
						<span className="sr-only">{m.loading()}</span>
					)}
					<span
						className={styles.bar}
						style={{ width: WIDTHS[(row + column) % WIDTHS.length] }}
					/>
				</td>
			))}
		</tr>
	));
}
