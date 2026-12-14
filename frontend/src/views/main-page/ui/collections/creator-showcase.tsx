import Image from "next/image";
import Link from "next/link";
import type { Creator } from "@/entities/creator";
import { HorizontalSection } from "./horizontal-section";
import styles from "./creator-showcase.module.scss";

export function CreatorShowcase({ creators }: { creators: readonly Creator[] }) {
  return (
    <HorizontalSection id="creators" title="Популярные авторы" variant="creator">
      {creators.map((creator) => (
        <li key={creator.id}>
          <Link className={styles.creator} href={`/authors/${creator.id}`}>
            <Image alt="" className={styles.avatar} height={96} src={creator.avatar} width={96} />
            <span className={styles.name}>{creator.name}</span>
            <span className={styles.channel}>{creator.channel}</span>
          </Link>
        </li>
      ))}
    </HorizontalSection>
  );
}
