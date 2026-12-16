import { Download } from "lucide-react";

import type { DownloadPlatform } from "../../../model/platforms.data";
import styles from "../../styles/download-platforms.module.scss";

export function PlatformCard({ name, details, icon: Icon, href }: DownloadPlatform) {
  return (
    <article aria-label={name} className={styles.card}>
      <span className={styles.icon}><Icon aria-hidden="true" /></span>
      <div className={styles.platformInfo}>
        <p className={styles.platformName}>{name}</p>
        <p className={styles.platformDetails}>{details}</p>
      </div>
      {href ? (
        <a aria-label={`Скачать Veyra для ${name}`} className={styles.download} href={href}>
          <Download aria-hidden="true" /> Скачать
        </a>
      ) : <p className={styles.status}>Сборка недоступна</p>}
    </article>
  );
}
