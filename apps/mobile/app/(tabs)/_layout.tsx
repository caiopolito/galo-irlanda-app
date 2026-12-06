import { colors } from "@galo/tokens";
import { Redirect, Tabs } from "expo-router";
import { useMe } from "../../src/lib/me";
import { texts } from "../../src/lib/texts";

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
					borderTopColor: colors.line,
				},
				tabBarLabelStyle: { fontFamily: "Figtree_700Bold", fontSize: 12 },
				// Sem ícones por enquanto: o rótulo ocupa a barra toda e continua com alvo grande.
				tabBarIconStyle: { display: "none" },
				tabBarItemStyle: { justifyContent: "center", minHeight: 48 },
			}}
		>
			<Tabs.Screen name="card" options={{ title: texts.tabCard }} />
			<Tabs.Screen name="events" options={{ title: texts.tabGames }} />
			<Tabs.Screen name="profile" options={{ title: texts.tabProfile }} />
		</Tabs>
	);
}
