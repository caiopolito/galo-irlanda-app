import { createFileRoute, Link } from "@tanstack/react-router";
import { SiteFooter } from "#/components/layout/SiteFooter";
import { SiteHeader } from "#/components/layout/SiteHeader";
import styles from "#/features/account/privacy.module.css";

/** Quem responde pelos dados. */
const CONTROLLER = "Galo Irlanda";
const CONTACT = "privacy@galoirlanda.com";

export const Route = createFileRoute("/privacidade")({
	head: () => ({
		meta: [
			{ title: "Privacidade · Galo Irlanda" },
			{
				name: "description",
				content: "O que o site da torcida guarda sobre você, e por quê.",
			},
		],
	}),
	component: Privacy,
});

function Privacy() {
	return (
		<>
			<SiteHeader />
			<main className={styles.page}>
				<h1>Privacidade</h1>
				<p>
					Quem responde pelos dados deste site é {CONTROLLER}. Para qualquer
					assunto sobre os seus dados, escreva para{" "}
					<a href={`mailto:${CONTACT}`}>{CONTACT}</a>.
				</p>

				<h2>O que guardamos</h2>
				<ul>
					<li>
						<strong>Conta:</strong> e-mail, nome, telefone, cidade (se você
						informar) e se quer receber novidades.
					</li>
					<li>
						<strong>Sócios:</strong> número da carteirinha, situação e tipo da
						assinatura, kit, presenças em eventos, participação em votações e as
						fotos em que você foi marcado (só se aceitar; sem reconhecimento
						facial).
					</li>
					<li>
						<strong>Acesso:</strong> um cookie para manter você logado, e o
						navegador usado em cada sessão. Não usamos cookies de propaganda.
					</li>
				</ul>

				<h2>Para quê</h2>
				<p>
					Para você entrar no site, ter a carteirinha e os benefícios de sócio,
					receber o kit e, se quiser, as novidades. Não vendemos seus dados.
				</p>

				<h2>Quem processa para nós</h2>
				<ul>
					<li>Stripe: pagamentos. O número do cartão nunca passa pelo site.</li>
					<li>Resend: envio dos e-mails do site.</li>
					<li>Cloudflare: o site e o armazenamento de fotos e documentos.</li>
					<li>Fly.io e Neon: a aplicação e o banco de dados.</li>
					<li>Google: só se você salvar a carteirinha no Google Wallet.</li>
				</ul>

				<h2>Por quanto tempo</h2>
				<p>
					Enquanto a conta existir. Links de acesso e sessões vencidos são
					apagados automaticamente. O Stripe mantém os registros de pagamento
					pelo prazo que a lei exige dele.
				</p>

				<h2>Seus direitos</h2>
				<ul>
					<li>
						Ver e corrigir seus dados, e mudar o envio de novidades, em{" "}
						<Link to="/conta">Sua conta</Link>.
					</li>
					<li>
						Excluir a conta no mesmo lugar. Os dados pessoais são anonimizados
						na hora.
					</li>
					<li>Pedir uma cópia dos seus dados pelo e-mail acima.</li>
					<li>
						Reclamar à autoridade de proteção de dados da Irlanda, a{" "}
						<a href="https://www.dataprotection.ie">
							Data Protection Commission
						</a>
						.
					</li>
				</ul>
			</main>
			<SiteFooter />
		</>
	);
}
