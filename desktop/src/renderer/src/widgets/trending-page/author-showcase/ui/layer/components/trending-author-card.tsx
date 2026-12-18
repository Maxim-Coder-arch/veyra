import { Image } from "@/shared/ui/image";
import { Link } from "@/shared/ui/link";

import { ArrowUpRight } from "lucide-react";

import type { Creator } from "@/entities/creator";

import styles from "../../styles/trending-author-card.module.scss";

export function TrendingAuthorCard({ creator }: { creator: Creator }) {
  return (
    <Link
      aria-label={`${creator.name} — ${creator.channel}`}
      className={styles.card}
      href={`/authors/${creator.id}`}
    >
      <span className={styles.top}>
        <Image
          alt=""
          className={styles.avatar}
          height={64}
          src={creator.avatar}
          width={64}
        />

        <ArrowUpRight aria-hidden="true" className={styles.arrow} />
      </span>

      <span className={styles.name}>{creator.name}</span>

      <span className={styles.channel}>{creator.channel}</span>

      <span className={styles.bio}>{creator.description}</span>
    </Link>
  );
}
