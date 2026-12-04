import { useQuery } from "@tanstack/react-query";
import { api, unwrap } from "#/lib/api";

export const accountKey = ["account"] as const;

export const useAccount = () =>
	useQuery({
		queryKey: accountKey,
		queryFn: () => unwrap(api.GET("/api/account")),
	});
