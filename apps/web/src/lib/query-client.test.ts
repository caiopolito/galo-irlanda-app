import { MutationObserver, type MutationOptions } from "@tanstack/react-query";
import { afterEach, describe, expect, it } from "vitest";
import { ApiError } from "./api";
import { clearToasts, getToasts } from "./feedback/toast-store";
import { createQueryClient } from "./query-client";

const run = (options: MutationOptions) =>
	new MutationObserver(createQueryClient(), options).mutate().catch(() => {});
const shown = () => getToasts().map(({ tone, message }) => [tone, message]);
const fail = (error: Error) => () => Promise.reject(error);

describe("mutation feedback", () => {
	afterEach(clearToasts);

	it("announces success only when the mutation asks for it", async () => {
		await run({ mutationFn: async () => null });
		expect(shown()).toEqual([]);
		await run({ mutationFn: async () => null, meta: { success: "Salvo." } });
		expect(shown()).toEqual([["success", "Salvo."]]);
	});

	it("shows the API's field message on failure", async () => {
		const error = new ApiError(400, { errors: { answer: ["Lotou."] } });
		await run({ mutationFn: fail(error) });
		expect(shown()).toEqual([["error", "Lotou."]]);
	});

	it("explains a network failure", async () => {
		await run({ mutationFn: fail(new TypeError("Failed to fetch")) });
		expect(shown()[0][1]).toContain("Confira a internet");
	});

	it("stays quiet when the screen shows the error itself", async () => {
		await run({
			mutationFn: fail(new ApiError(500)),
			meta: { inlineError: true },
		});
		expect(shown()).toEqual([]);
	});
});
