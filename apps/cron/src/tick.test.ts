import { describe, expect, it, vi } from "vitest";
import { tick } from "./tick.ts";

const env = { API_URL: "https://api.teste", INTERNAL_SECRET: "segredo" };
const noWait = () => Promise.resolve();
const answers = (...statuses: number[]) => {
	const send = vi.fn<typeof fetch>();
	for (const status of statuses)
		send.mockResolvedValueOnce(new Response(null, { status }));
	return send;
};

describe("tick", () => {
	it("posts to the internal endpoint with the secret", async () => {
		const send = answers(200);

		await tick(env, send, noWait);

		expect(send).toHaveBeenCalledTimes(1);
		const [url, init] = send.mock.calls[0];
		expect(url).toBe("https://api.teste/internal/cron/tick");
		expect(init?.method).toBe("POST");
		expect(init?.headers).toEqual({ "X-Internal-Secret": "segredo" });
	});

	it("tries again while the API is waking up", async () => {
		const send = vi.fn<typeof fetch>();
		send
			.mockRejectedValueOnce(new Error("rede"))
			.mockResolvedValueOnce(new Response(null, { status: 200 }));

		await tick(env, send, noWait);

		expect(send).toHaveBeenCalledTimes(2);
	});

	it("fails after three server errors", async () => {
		const send = answers(500, 502, 503);

		await expect(tick(env, send, noWait)).rejects.toThrow("503");
		expect(send).toHaveBeenCalledTimes(3);
	});

	it("does not retry a refused secret", async () => {
		const send = answers(401);

		await expect(tick(env, send, noWait)).rejects.toThrow("401");
		expect(send).toHaveBeenCalledTimes(1);
	});

	it("needs the secret", async () => {
		const send = answers(200);

		await expect(
			tick({ ...env, INTERNAL_SECRET: "" }, send, noWait),
		).rejects.toThrow("INTERNAL_SECRET");
		expect(send).not.toHaveBeenCalled();
	});
});
