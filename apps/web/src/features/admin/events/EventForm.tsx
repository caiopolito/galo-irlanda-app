import type { Schemas } from "@galo/api-client";
import { useQuery } from "@tanstack/react-query";
import { type FormEvent, useState } from "react";
import { AdminButton } from "#/features/admin/ui/AdminButton";
import styles from "#/features/admin/ui/admin.module.css";
import { EnglishFields } from "#/features/admin/ui/EnglishFields";
import {
	Field,
	inputClass,
	selectClass,
	textareaClass,
} from "#/features/admin/ui/Field";
import { EVENT_KIND, EVENT_STATUS } from "#/features/admin/ui/labels";
import { Notice } from "#/features/admin/ui/Notice";
import { PhotoPicker } from "#/features/admin/ui/PhotoPicker";
import { ApiError, api, unwrap } from "#/lib/api";
import { formatDualTime, fromZonedInput, toZonedInput } from "#/lib/time";
import { m } from "#/paraglide/messages.js";
import { type FixtureItem, FixturePicker } from "./FixturePicker";

const OTHER_PLACE = "__outro__";

export interface EventFormValues {
	kind: Schemas["EventKind"];
	title: string;
	titleEn: string;
	startsAt: string; // datetime-local em Dublin
	cityCode: string;
	venueId: string; // id, "" ou OTHER_PLACE
	venueNote: string;
	venueNoteEn: string;
	opponent: string;
	competition: string;
	homeTrip: string;
	homeTripEn: string;
	descriptionMd: string;
	coverPhotoId: string | null;
	status: Schemas["EventStatus"];
	capacity: string;
	spotsTaken: string;
	publish: boolean;
	/** Jogo do calendário: horário, adversário e campeonato vêm dele (ADR 0020). */
	fixtureId: string;
}

export const emptyEvent: EventFormValues = {
	kind: "match",
	title: "Atlético x ",
	titleEn: "",
	startsAt: "",
	cityCode: "DUB",
	venueId: "",
	venueNote: "",
	venueNoteEn: "",
	opponent: "",
	competition: "",
	homeTrip: "",
	homeTripEn: "",
	descriptionMd: "",
	coverPhotoId: null,
	status: "scheduled",
	capacity: "",
	spotsTaken: "0",
	publish: false,
	fixtureId: "",
};

export function eventToForm(
	event: Schemas["GetEventResponse"],
): EventFormValues {
	return {
		kind: event.kind,
		title: event.title,
		titleEn: event.titleEn ?? "",
		startsAt: toZonedInput(event.startsAt, "dublin"),
		cityCode: event.cityCode.trim(),
		venueId: event.venueId ?? (event.venueNote ? OTHER_PLACE : ""),
		venueNote: event.venueNote ?? "",
		venueNoteEn: event.venueNoteEn ?? "",
		opponent: event.opponent ?? "",
		competition: event.competition ?? "",
		homeTrip: event.homeTrip ?? "",
		homeTripEn: event.homeTripEn ?? "",
		descriptionMd: event.descriptionMd ?? "",
		coverPhotoId: event.coverPhotoId,
		status: event.status,
		capacity: event.capacity?.toString() ?? "",
		spotsTaken: event.spotsTaken.toString(),
		publish: event.isPublished,
		fixtureId: event.fixtureId ?? "",
	};
}

/** Corpo comum de criação e edição, no formato da API. */
export function formToRequest(values: EventFormValues) {
	const nullable = (value: string) =>
		value.trim() === "" ? null : value.trim();
	const isOther = values.venueId === OTHER_PLACE || values.venueId === "";
	return {
		kind: values.kind,
		title: values.title.trim(),
		titleEn: nullable(values.titleEn),
		startsAt: fromZonedInput(values.startsAt, "dublin"),
		cityCode: values.cityCode,
		venueId: isOther ? null : values.venueId,
		venueNote: isOther ? nullable(values.venueNote) : null,
		venueNoteEn: isOther ? nullable(values.venueNoteEn) : null,
		opponent: values.kind === "match" ? nullable(values.opponent) : null,
		competition: values.kind === "match" ? nullable(values.competition) : null,
		homeTrip: nullable(values.homeTrip),
		homeTripEn: nullable(values.homeTripEn),
		descriptionMd: nullable(values.descriptionMd),
		coverPhotoId: values.coverPhotoId,
		status: values.status,
		capacity: values.capacity === "" ? null : Number(values.capacity),
		spotsTaken: Number(values.spotsTaken || 0),
	};
}

interface EventFormProps {
	initial: EventFormValues;
	isNew: boolean;
	saving: boolean;
	error: unknown;
	onSubmit: (values: EventFormValues) => void;
	extraActions?: React.ReactNode;
}

export function EventForm({
	initial,
	isNew,
	saving,
	error,
	onSubmit,
	extraActions,
}: EventFormProps) {
	const [values, setValues] = useState(initial);
	const set = <K extends keyof EventFormValues>(
		key: K,
		value: EventFormValues[K],
	) => setValues((current) => ({ ...current, [key]: value }));
	const apiError = error instanceof ApiError ? error : null;

	const cities = useQuery({
		queryKey: ["cities"],
		queryFn: () => unwrap(api.GET("/api/admin/cities")),
	});
	const venues = useQuery({
		queryKey: ["venues"],
		queryFn: () => unwrap(api.GET("/api/admin/venues")),
	});
	const cityVenues = (venues.data ?? []).filter(
		(v) => v.cityCode.trim() === values.cityCode && v.isActive,
	);

	const linked = values.fixtureId !== "";
	// Na criação o título nasce "Atlético x Adversário" no servidor; depois dá para editar.
	const titleLocked = linked && isNew;

	const pickFixture = (fixture: FixtureItem | null) =>
		setValues((current) =>
			fixture === null
				? { ...current, fixtureId: "" }
				: {
						...current,
						fixtureId: fixture.id,
						kind: "match",
						title: `Atlético x ${fixture.opponent}`,
						startsAt: toZonedInput(fixture.startsAt, "dublin"),
						opponent: fixture.opponent,
						competition: fixture.competition,
						status:
							fixture.status === "postponed" || fixture.status === "cancelled"
								? fixture.status
								: current.status,
					},
		);

	const submit = (event: FormEvent) => {
		event.preventDefault();
		onSubmit(values);
	};

	const preview = values.startsAt
		? formatDualTime(new Date(fromZonedInput(values.startsAt, "dublin")))
		: null;
	const isMatch = values.kind === "match";

	return (
		<form className={styles.page} onSubmit={submit}>
			{apiError && <Notice tone="error">{apiError.summary}</Notice>}

			<section className={styles.card}>
				<h2 className={styles.cardTitle}>{m.adm_what_when()}</h2>
				<div className={styles.form}>
					{isNew && (
						<FixturePicker
							label={m.adm_fixture()}
							hint={m.adm_fixture_hint()}
							value={values.fixtureId}
							onChange={pickFixture}
						/>
					)}
					<Field label={m.adm_kind()}>
						{(id) => (
							<select
								id={id}
								className={selectClass(false)}
								disabled={linked}
								value={values.kind}
								onChange={(e) =>
									set("kind", e.target.value as Schemas["EventKind"])
								}
							>
								{Object.entries(EVENT_KIND).map(([value, label]) => (
									<option key={value} value={value}>
										{label}
									</option>
								))}
							</select>
						)}
					</Field>
					<Field
						label={m.adm_title()}
						error={apiError?.field("title")}
						hint={m.adm_title_hint()}
					>
						{(id, invalid) => (
							<input
								id={id}
								required
								maxLength={120}
								disabled={titleLocked}
								className={inputClass(invalid)}
								value={values.title}
								onChange={(e) => set("title", e.target.value)}
							/>
						)}
					</Field>
					{isMatch && (
						<>
							<Field
								label={m.adm_opponent()}
								error={apiError?.field("opponent")}
							>
								{(id, invalid) => (
									<input
										id={id}
										disabled={linked}
										className={inputClass(invalid)}
										value={values.opponent}
										onChange={(e) => set("opponent", e.target.value)}
									/>
								)}
							</Field>
							<Field label={m.adm_competition()}>
								{(id) => (
									<input
										id={id}
										disabled={linked}
										className={inputClass(false)}
										placeholder={m.adm_competition_ph()}
										value={values.competition}
										onChange={(e) => set("competition", e.target.value)}
									/>
								)}
							</Field>
						</>
					)}
					<Field
						label={m.adm_date_dublin()}
						error={apiError?.field("startsAt")}
						hint={preview ?? m.adm_irish_time()}
					>
						{(id, invalid) => (
							<input
								id={id}
								type="datetime-local"
								required
								disabled={linked}
								className={inputClass(invalid)}
								value={values.startsAt}
								onChange={(e) => set("startsAt", e.target.value)}
							/>
						)}
					</Field>
					<Field label={m.adm_situation()}>
						{(id) => (
							<select
								id={id}
								className={selectClass(false)}
								value={values.status}
								onChange={(e) =>
									set("status", e.target.value as Schemas["EventStatus"])
								}
							>
								{Object.entries(EVENT_STATUS).map(([value, label]) => (
									<option key={value} value={value}>
										{label}
									</option>
								))}
							</select>
						)}
					</Field>
				</div>
			</section>

			<section className={styles.card}>
				<h2 className={styles.cardTitle}>{m.adm_where()}</h2>
				<div className={styles.form}>
					<Field label={m.adm_city()} error={apiError?.field("cityCode")}>
						{(id, invalid) => (
							<select
								id={id}
								className={selectClass(invalid)}
								value={values.cityCode}
								onChange={(e) =>
									setValues((v) => ({
										...v,
										cityCode: e.target.value,
										venueId: "",
									}))
								}
							>
								{cities.data?.map((city) => (
									<option key={city.code} value={city.code.trim()}>
										{city.name}
									</option>
								))}
							</select>
						)}
					</Field>
					<Field
						label={m.adm_venue()}
						error={apiError?.field("venueId")}
						hint={m.adm_venue_hint()}
					>
						{(id, invalid) => (
							<select
								id={id}
								className={selectClass(invalid)}
								value={values.venueId}
								onChange={(e) => set("venueId", e.target.value)}
							>
								<option value="">{m.adm_choose()}</option>
								{cityVenues.map((venue) => (
									<option key={venue.id} value={venue.id}>
										{venue.name}
										{venue.neighborhood ? ` (${venue.neighborhood})` : ""}
									</option>
								))}
								<option value={OTHER_PLACE}>{m.adm_other_tbd()}</option>
							</select>
						)}
					</Field>
					{(values.venueId === OTHER_PLACE || values.venueId === "") && (
						<Field
							label={m.adm_describe_venue()}
							error={apiError?.field("venueNote")}
						>
							{(id, invalid) => (
								<input
									id={id}
									className={inputClass(invalid)}
									placeholder={m.adm_describe_venue_ph()}
									value={values.venueNote}
									onChange={(e) => set("venueNote", e.target.value)}
								/>
							)}
						</Field>
					)}
					<Field label={m.adm_way_home()} hint={m.adm_way_home_hint()}>
						{(id) => (
							<input
								id={id}
								className={inputClass(false)}
								value={values.homeTrip}
								onChange={(e) => set("homeTrip", e.target.value)}
							/>
						)}
					</Field>
				</div>
			</section>

			<section className={styles.card}>
				<h2 className={styles.cardTitle}>{m.adm_details()}</h2>
				<div className={styles.form}>
					<Field label={m.adm_capacity()} hint={m.adm_capacity_hint()}>
						{(id) => (
							<input
								id={id}
								type="number"
								min={1}
								className={inputClass(false)}
								value={values.capacity}
								onChange={(e) => set("capacity", e.target.value)}
							/>
						)}
					</Field>
					<Field label={m.adm_taken()} error={apiError?.field("spotsTaken")}>
						{(id, invalid) => (
							<input
								id={id}
								type="number"
								min={0}
								className={inputClass(invalid)}
								value={values.spotsTaken}
								onChange={(e) => set("spotsTaken", e.target.value)}
							/>
						)}
					</Field>
					<Field label={m.adm_cover()} full hint={m.adm_cover_hint()}>
						{() => (
							<PhotoPicker
								value={values.coverPhotoId}
								onChange={(id) => set("coverPhotoId", id)}
							/>
						)}
					</Field>
					<Field label={m.adm_description()} full hint={m.adm_markdown()}>
						{(id) => (
							<textarea
								id={id}
								className={textareaClass(false)}
								value={values.descriptionMd}
								onChange={(e) => set("descriptionMd", e.target.value)}
							/>
						)}
					</Field>
					{isNew && (
						<label className={`${styles.checkbox} ${styles.full}`}>
							<input
								type="checkbox"
								checked={values.publish}
								onChange={(e) => set("publish", e.target.checked)}
							/>
							{m.adm_publish_on_save()}
						</label>
					)}
				</div>
			</section>

			<section className={styles.card}>
				<EnglishFields
					filled={Boolean(
						initial.titleEn || initial.venueNoteEn || initial.homeTripEn,
					)}
				>
					<Field label={m.adm_title()}>
						{(id) => (
							<input
								id={id}
								maxLength={120}
								className={inputClass(false)}
								value={values.titleEn}
								onChange={(e) => set("titleEn", e.target.value)}
							/>
						)}
					</Field>
					{(values.venueId === OTHER_PLACE || values.venueId === "") && (
						<Field label={m.adm_describe_venue()}>
							{(id) => (
								<input
									id={id}
									maxLength={120}
									className={inputClass(false)}
									value={values.venueNoteEn}
									onChange={(e) => set("venueNoteEn", e.target.value)}
								/>
							)}
						</Field>
					)}
					<Field label={m.adm_way_home()}>
						{(id) => (
							<input
								id={id}
								maxLength={200}
								className={inputClass(false)}
								value={values.homeTripEn}
								onChange={(e) => set("homeTripEn", e.target.value)}
							/>
						)}
					</Field>
				</EnglishFields>
			</section>

			<div className={styles.actions}>
				<AdminButton
					type="submit"
					variant="primary"
					busy={saving}
					busyLabel={m.adm_saving()}
				>
					{isNew ? m.adm_create_event() : m.adm_save_changes()}
				</AdminButton>
				{extraActions}
			</div>
		</form>
	);
}
