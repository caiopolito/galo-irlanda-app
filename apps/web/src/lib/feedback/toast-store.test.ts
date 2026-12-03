import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import {
	clearToasts,
	getToasts,
	showToast,
	TOAST_DURATION,
} from "./toast-store";

const messages = () => getToasts().map((t) => t.message);

describe("toast store", () => {
	beforeEach(() => vi.useFakeTimers());
	afterEach(() => {
		clearToasts();
		vi.useRealTimers();
	});

	it("removes a toast after its duration", () => {
		showToast("success", "Salvo.");
		vi.advanceTimersByTime(TOAST_DURATION.success - 1);
		expect(messages()).toEqual(["Salvo."]);
		vi.advanceTimersByTime(1);
		expect(messages()).toEqual([]);
	});

	it("renews a repeated message instead of stacking it", () => {
		showToast("success", "Salvo.");
		vi.advanceTimersByTime(3000);
		showToast("success", "Salvo.");
		vi.advanceTimersByTime(3000);
		expect(messages()).toEqual(["Salvo."]);
	});

	it("keeps only the three most recent", () => {
		for (const message of ["1", "2", "3", "4"]) showToast("info", message);
		expect(messages()).toEqual(["2", "3", "4"]);
	});
});
