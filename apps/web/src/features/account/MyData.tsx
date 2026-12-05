import admin from "#/features/admin/ui/admin.module.css";
import { apiBaseUrl } from "#/lib/api";
import { cx } from "#/lib/cx";
import { m } from "#/paraglide/messages.js";

/** "Baixar meus dados" (GDPR): um link, para o navegador salvar o arquivo (o cookie vai junto). */
export function MyData() {
	return (
		<section className={admin.card}>
			<h2 className={admin.cardTitle}>{m.acc_data()}</h2>
			<p className={admin.muted} style={{ margin: 0 }}>
				{m.acc_data_text()}
			</p>
			<a
				href={`${apiBaseUrl}/api/account/export`}
				className={cx(admin.button, admin.secondary)}
				style={{ alignSelf: "flex-start", textDecoration: "none" }}
				download
			>
				{m.acc_data_download()}
			</a>
		</section>
	);
}
