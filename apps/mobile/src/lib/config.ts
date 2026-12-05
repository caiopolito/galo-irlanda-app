import Constants from "expo-constants";

const PRODUCTION = "https://api.galoirlanda.com";

// Em desenvolvimento o app sabe de que computador veio o código: a API local roda nele.
const devHost = __DEV__
	? Constants.expoConfig?.hostUri?.split(":")[0]
	: undefined;

/** `EXPO_PUBLIC_API_URL` manda; sem ela, a API local em desenvolvimento e a de produção no app publicado. */
export const API_URL =
	process.env.EXPO_PUBLIC_API_URL ||
	(devHost ? `http://${devHost}:5137` : PRODUCTION);

export const isProductionApi = API_URL === PRODUCTION;

/** Separa o que fica no aparelho: sessão e cópias de produção não se misturam com as locais. */
export const storageScope = isProductionApi ? "" : ".local";
