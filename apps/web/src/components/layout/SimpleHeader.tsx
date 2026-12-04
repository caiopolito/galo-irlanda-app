import { Brand } from "#/components/layout/Brand";
import { VisitorLanguageMenu } from "#/components/layout/LanguageMenu";
import { AccountMenu } from "#/features/account/AccountMenu";
import styles from "./SimpleHeader.module.css";

/** Marca e menu da conta, para telas sem navegação própria (ex.: "sem acesso"): dá para sair delas. */
export function SimpleHeader() {
	return (
		<header className={styles.header}>
			<Brand />
			<div className={styles.actions}>
				<VisitorLanguageMenu />
				<AccountMenu />
			</div>
		</header>
	);
}
