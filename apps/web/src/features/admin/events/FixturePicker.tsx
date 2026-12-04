import type { Schemas } from "@galo/api-client";
import { useQuery } from "@tanstack/react-query";
import { Field, selectClass } from "#/features/admin/ui/Field";
import { api, unwrap } from "#/lib/api";
import { formatDayMonth, formatDualTime } from "#/lib/time";
import { m } from "#/paraglide/messages.js";

export type FixtureItem = Schemas["ListFixturesItem"];

/** "03/12 · 00:30 Dublin · 21:30 BH · Atlético x Bahia · Brasileirão" */
function fixtureLabel(fixture: FixtureItem) {
	const date = new Date(fixture.startsAt);
	return `${formatDayMonth(date, "dublin")} · ${formatDualTime(date)} · Atlético x ${fixture.opponent} · ${fixture.competition}`;
}

interface FixturePickerProps {
	label: string;
	hint?: string;
	value: string;
	onChange: (fixture: FixtureItem | null) => void;
}

/** Jogos do calendário que ainda não têm evento (ADR 0020). */
export function FixturePicker({
	label,
	hint,
	value,
	onChange,
}: FixturePickerProps) {
	const fixtures = useQuery({
		queryKey: ["fixtures", "free"],
		queryFn: () =>
			unwrap(
				api.GET("/api/admin/fixtures", {
					params: { query: { freeOnly: true } },
				}),
			),
	});
	const items = fixtures.data?.items ?? [];

	return (
		<Field
			label={label}
			full
			hint={
				hint ??
				(fixtures.isSuccess && items.length === 0
					? m.adm_no_fixture()
					: undefined)
			}
		>
			{(id) => (
				<select
					id={id}
					className={selectClass(false)}
					value={value}
					disabled={fixtures.isPending}
					onChange={(e) =>
						onChange(items.find((item) => item.id === e.target.value) ?? null)
					}
				>
					<option value="">
						{fixtures.isPending
							? m.adm_loading_fixtures()
							: m.adm_type_by_hand()}
					</option>
					{items.map((item) => (
						<option key={item.id} value={item.id}>
							{fixtureLabel(item)}
						</option>
					))}
				</select>
			)}
		</Field>
	);
}
