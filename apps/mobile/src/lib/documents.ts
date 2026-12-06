import type { Schemas } from "@galo/api-client";
import { File, Paths } from "expo-file-system";
import * as Sharing from "expo-sharing";
import { API_URL } from "./config";
import { readToken } from "./session";

/**
 * Baixa o documento com a sessão do app (o endereço exige o token, que o navegador não tem) e abre a folha
 * de compartilhar do iOS: ver, salvar em Arquivos, mandar por AirDrop.
 */
export async function openDocument(doc: Schemas["MemberDocumentsItem"]) {
	const token = await readToken();
	const file = await File.downloadFileAsync(
		`${API_URL}/api/member/documents/${doc.id}/download`,
		new File(Paths.cache, doc.fileName),
		{
			headers: token ? { Authorization: `Bearer ${token}` } : {},
			idempotent: true,
		},
	);
	await Sharing.shareAsync(file.uri);
}
