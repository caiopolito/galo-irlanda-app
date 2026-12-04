import { useQuery } from "@tanstack/react-query";
import { unwrap } from "../api";
import { useApi } from "../api-context";

export const memberKeys = {
	me: ["member", "me"] as const,
	card: ["member", "card"] as const,
	events: ["member", "events"] as const,
	billing: ["member", "billing"] as const,
	polls: ["member", "polls"] as const,
	benefits: ["member", "benefits"] as const,
	photos: ["member", "photos"] as const,
	documents: ["member", "documents"] as const,
};

export const useMemberProfile = () => {
	const api = useApi();
	return useQuery({
		queryKey: memberKeys.me,
		queryFn: () => unwrap(api.GET("/api/member/me")),
	});
};
