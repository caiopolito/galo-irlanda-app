import { colors } from "@galo/tokens";
import { Redirect, Tabs } from "expo-router";
import { type ColorValue, Image, StyleSheet } from "react-native";
import { useMe } from "../../src/lib/me";
import { texts } from "../../src/lib/texts";
import { TabIcon, type TabIconName } from "../../src/ui/TabIcon";

const icon =
	(name: TabIconName) =>
	({ color }: { color: ColorValue }) => <TabIcon name={name} color={color} />;

/** Link direto para outra aba ainda volta para o início. */
export const unstable_settings = { initialRouteName: "card" };

/** A logo da torcida no lugar do ícone, com o mesmo espaço dos outros; anel âmbar na aba ativa. */
const logo = ({ focused }: { focused: boolean }) => (
	<Image
		source={require("../../assets/logo.png")}
		style={[styles.logo, focused && styles.focused]}
	/>
);

/** Barra de baixo da área do sócio (docs/DESIGN.md). Sem sessão ou sem ser sócio, volta para o início. */
export default function TabsLayout() {
	const me = useMe();
	if (me.isPending) return null;
	if (!me.data?.roles.includes("member")) return <Redirect href="/" />;

	return (
		<Tabs
			screenOptions={{
				headerShown: false,
				sceneStyle: { backgroundColor: colors.bg },
				tabBarActiveTintColor: colors.amber,
				tabBarInactiveTintColor: colors.muted,
				tabBarStyle: {
					backgroundColor: colors.bgDeep,
					borderTopWidth: 1,
					borderTopColor: colors.lineStrong,
					// Respiro entre o divisor e os ícones; a área segura de baixo o React Navigation soma sozinho.
					paddingTop: 10,
				},
				tabBarLabelStyle: {
					fontFamily: "Figtree_700Bold",
					fontSize: 12,
					marginTop: 2,
				},
				tabBarItemStyle: { minHeight: 48, gap: 2 },
			}}
		>
			<Tabs.Screen
				name="events"
				options={{ title: texts.tabGames, tabBarIcon: icon("games") }}
			/>
			<Tabs.Screen
				name="polls"
				options={{ title: texts.tabPolls, tabBarIcon: icon("polls") }}
			/>
			{/* No meio da barra: é a tela inicial do sócio, com a carteirinha. */}
			<Tabs.Screen
				name="card"
				options={{ title: texts.tabHome, tabBarIcon: logo }}
			/>
			<Tabs.Screen
				name="store"
				options={{ title: texts.shop, tabBarIcon: icon("shop") }}
			/>
			<Tabs.Screen
				name="more"
				options={{ title: texts.tabMore, tabBarIcon: icon("more") }}
			/>
		</Tabs>
	);
}

const styles = StyleSheet.create({
	// Do tamanho da caixa dos ícones de traço: o rótulo fica à mesma distância.
	logo: {
		width: 28,
		height: 28,
		borderRadius: 14,
		borderWidth: 1,
		borderColor: colors.lineStrong,
	},
	focused: { borderColor: colors.amber },
});
