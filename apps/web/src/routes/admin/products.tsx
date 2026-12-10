import { useQuery } from "@tanstack/react-query";
import { createFileRoute } from "@tanstack/react-router";
import { LoadError } from "#/components/feedback/LoadError";
import { Skeleton } from "#/components/feedback/Skeleton";
import styles from "#/features/admin/ui/admin.module.css";
import { PageHeader } from "#/features/admin/ui/PageHeader";
import { BatchPanel } from "#/features/shop/admin/BatchPanel";
import { PostageRates } from "#/features/shop/admin/PostageRates";
import { ProductForm } from "#/features/shop/admin/ProductForm";
import { api, unwrap } from "#/lib/api";
import { m } from "#/paraglide/messages.js";

export const Route = createFileRoute("/admin/products")({
	component: Products,
});

function Products() {
	const products = useQuery({
		queryKey: ["shop", "admin", "products"],
		queryFn: () => unwrap(api.GET("/api/admin/shop/products")),
	});
	return (
		<div className={styles.page}>
			<PageHeader title={m.adm_shop()} subtitle={m.adm_shop_sub()} />
			{products.isPending && <Skeleton />}
			{products.isError && <LoadError query={products} />}
			{products.data?.map((product) => (
				<details key={product.id} className={styles.card}>
					<summary className={styles.englishSummary}>
						{product.name}
						{!product.isActive && ` · ${m.adm_product_hidden()}`}
					</summary>
					<div className={styles.page}>
						{/* Vender muda o estoque e a versão: o formulário recomeça com os números novos. */}
						<ProductForm
							key={[
								product.version,
								...product.variants.map((v) => v.version),
							].join()}
							product={product}
						/>
						{product.kind === "batch" && <BatchPanel product={product} />}
					</div>
				</details>
			))}
			<section className={styles.card}>
				<h2 className={styles.cardTitle}>{m.adm_new_product()}</h2>
				<ProductForm product={null} />
			</section>
			<PostageRates />
		</div>
	);
}
