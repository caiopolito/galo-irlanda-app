import { useQuery } from "@tanstack/react-query";
import { api, unwrap } from "#/lib/api";

export function usePlans() {
	return useQuery({
		queryKey: ["membership-plans"],
		queryFn: () => unwrap(api.GET("/api/public/membership/plans")),
	});
}
