import type { Schemas } from "@galo/api-client";
import { File, Paths } from "expo-file-system";
import * as Sharing from "expo-sharing";
import { API_URL } from "./config";
import { readToken } from "./session";

/** Baixa um arquivo da API com a sessão do app (o endereço exige o token, que o navegador não tem). */
async function download(path: string, fileName: string) {
	const token = await readToken();
	return File.downloadFileAsync(
		`${API_URL}${path}`,
		new File(Paths.cache, fileName),
		{
			headers: token ? { Authorization: `Bearer ${token}` } : {},
			idempotent: true,
		},
	);
}

/** Documento da torcida: baixa e abre a folha de compartilhar do iOS (ver, salvar em Arquivos, AirDrop). */
export async function openDocument(doc: Schemas["MemberDocumentsItem"]) {
	const file = await download(
		`/api/member/documents/${doc.id}/download`,
		doc.fileName,
	);
	await Sharing.shareAsync(file.uri);
}

/** Passe da Apple Wallet (ADR 0037): o iOS abre o `.pkpass` com o botão "Adicionar". */
export async function openApplePass(locale: string) {
	const file = await download(
		`/api/member/card/apple-wallet?ui-culture=${locale}`,
		"galo-irlanda.pkpass",
	);
	await Sharing.shareAsync(file.uri, {
		mimeType: "application/vnd.apple.pkpass",
		UTI: "com.apple.pkpass",
	});
}
