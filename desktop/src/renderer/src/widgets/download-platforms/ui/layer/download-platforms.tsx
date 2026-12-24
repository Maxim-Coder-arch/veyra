import { platformGroups } from "../../model/platforms.data";
import { PlatformCard } from "./components/platform-card";

import styles from "../styles/download-platforms.module.scss";

export const DownloadPlatforms = () => (
  <section aria-labelledby="platforms-title" className={styles.section}>
    <h2 className={styles.title} id="platforms-title" tabIndex={-1}>
      Выбери платформу
    </h2>
    <div className={styles.groups}>
      {platformGroups.map(({ id, title, platforms }) => (
        <section aria-labelledby={`platform-${id}`} className={styles.group} key={id}>
          <h3 className={styles.groupTitle} id={`platform-${id}`}>
            {title}
          </h3>
          <ul className={styles.cards}>
            {platforms.map((platform) => (
              <li key={platform.name}>
                <PlatformCard {...platform} />
              </li>
            ))}
          </ul>
        </section>
      ))}
    </div>
  </section>
);
