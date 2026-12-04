import { useQuery } from "@tanstack/react-query";
import { unwrap } from "../api";
import { useApi } from "../api-context";

export const accountKey = ["account"] as const;

export const useAccount = () => {
	const api = useApi();
	return useQuery({
		queryKey: accountKey,
		queryFn: () => unwrap(api.GET("/api/account")),
	});
};
