import Image from "next/image";
import Link from "next/link";

import { CreatorCardProps } from "../../../model/type";

import styles from "../../styles/creator-showcase.module.scss";

export const CreatorCard = ({ creator }: CreatorCardProps) => (
  <li>
    <Link className={styles.creator} href={`/authors/${creator.id}`}>
      <Image
        alt=""
        className={styles.avatar}
        height={96}
        src={creator.avatar}
        width={96}
      />

      <span className={styles.name}>{creator.name}</span>

      <span className={styles.channel}>{creator.channel}</span>
    </Link>
  </li>
);