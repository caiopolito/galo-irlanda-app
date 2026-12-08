import type { ColorValue } from "react-native";
import Svg, { Circle, Path, Rect } from "react-native-svg";

export type TabIconName = "card" | "games" | "polls" | "profile" | "more";

/** Ícones de traço da barra de baixo, na cor da aba (âmbar na ativa). Decorativos: o rótulo já diz o que é. */
export function TabIcon({
	name,
	color,
	size = 24,
}: {
	name: TabIconName;
	color: ColorValue;
	size?: number;
}) {
	return (
		<Svg
			width={size}
			height={size}
			viewBox="0 0 24 24"
			fill="none"
			stroke={color}
			strokeWidth={1.8}
			strokeLinecap="round"
			strokeLinejoin="round"
			accessibilityElementsHidden
			importantForAccessibility="no"
		>
			{name === "card" && (
				// Cartão de embarque: retângulo com o picote e as linhas de dados.
				<>
					<Rect x="3" y="5" width="18" height="14" rx="3" />
					<Path d="M15 5v14" strokeDasharray="2 2.5" />
					<Path d="M7 10h4M7 14h3" />
				</>
			)}
			{name === "games" && (
				// Calendário de jogos.
				<>
					<Rect x="3.5" y="5" width="17" height="15" rx="3" />
					<Path d="M3.5 10h17M8 3v4M16 3v4" />
					<Circle cx="12" cy="15" r="1.4" />
				</>
			)}
			{name === "polls" && (
				// Urna: caixa com a fenda e o voto entrando.
				<>
					<Rect x="4" y="11" width="16" height="9" rx="2.5" />
					<Path d="M9 11h6" />
					<Path d="M8.5 3.5h7v7h-7z" />
					<Path d="M10.5 7l1.2 1.2 2-2.4" />
				</>
			)}
			{name === "profile" && (
				<>
					<Circle cx="12" cy="8.5" r="3.5" />
					<Path d="M5 20c0-3.6 3.1-6 7-6s7 2.4 7 6" />
				</>
			)}
			{name === "more" && (
				// Três pontos num círculo.
				<>
					<Circle cx="12" cy="12" r="9" />
					<Path d="M8 12h.01M12 12h.01M16 12h.01" strokeWidth={2.6} />
				</>
			)}
		</Svg>
	);
}
