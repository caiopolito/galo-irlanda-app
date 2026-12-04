import { Photo } from "#/components/ui/Photo";
import { Placeholder } from "#/components/ui/Placeholder";
import { SectionHeader } from "#/components/ui/SectionHeader";
import { links } from "#/config/links";
import { formatDayMonth } from "#/lib/time";
import { m } from "#/paraglide/messages.js";
import type { LandingContent } from "../types";
import styles from "./News.module.css";

export function News({ news }: { news: LandingContent["news"] }) {
	// A seção fica mesmo vazia: o menu "Da Torcida" precisa ter para onde ir.
	const empty = news.length === 0;

	return (
		<section id="news" className={styles.section} aria-labelledby="news-title">
			<div className={styles.inner}>
				<SectionHeader
					id="news-title"
					title={m.nav_news()}
					aside={
						!empty && (
							<a href={links.allNews} className={styles.all}>
								{m.all_news()}
							</a>
						)
					}
				/>
				{empty && <p className={styles.empty}>{m.news_empty()}</p>}
				<ul className={styles.list}>
					{news.map((item) => (
						<li key={item.slug} className={styles.item}>
							{item.cover ? (
								<Photo
									photo={item.cover}
									sizes="(min-width: 720px) 400px, 100vw"
									className={styles.image}
								/>
							) : (
								<Placeholder className={styles.image} />
							)}
							<div className={styles.text}>
								<span className={styles.meta}>
									{item.category ? `${item.category} · ` : ""}
									{formatDayMonth(new Date(item.publishedAt), "dublin")}
								</span>
								<h3 className={styles.title}>{item.title}</h3>
							</div>
						</li>
					))}
				</ul>
			</div>
		</section>
	);
}
