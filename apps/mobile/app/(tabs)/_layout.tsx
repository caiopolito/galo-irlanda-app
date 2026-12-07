import { colors } from "@galo/tokens";
import { Redirect, Tabs } from "expo-router";
import type { ColorValue } from "react-native";
import { useMe } from "../../src/lib/me";
import { texts } from "../../src/lib/texts";
import { TabIcon, type TabIconName } from "../../src/ui/TabIcon";

const icon =
	(name: TabIconName) =>
	({ color }: { color: ColorValue }) => <TabIcon name={name} color={color} />;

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
				name="card"
				options={{ title: texts.tabCard, tabBarIcon: icon("card") }}
			/>
			<Tabs.Screen
				name="events"
				options={{ title: texts.tabGames, tabBarIcon: icon("games") }}
			/>
			<Tabs.Screen
				name="polls"
				options={{ title: texts.tabPolls, tabBarIcon: icon("polls") }}
			/>
			<Tabs.Screen
				name="profile"
				options={{ title: texts.tabProfile, tabBarIcon: icon("profile") }}
			/>
			<Tabs.Screen
				name="more"
				options={{ title: texts.tabMore, tabBarIcon: icon("more") }}
			/>
		</Tabs>
	);
}
