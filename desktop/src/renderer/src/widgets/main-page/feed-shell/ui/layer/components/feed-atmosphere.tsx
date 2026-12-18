import { atmosphereLayers } from "../../../helpers/atmosphere-layers";

import styles from "../../styles/feed-shell.module.scss";

export const FeedAtmosphere = () => (
  <>
    <div className={styles.atmospheres} aria-hidden="true">
      {atmosphereLayers.map((layer) => (
        <div className={styles[layer]} key={layer} />
      ))}
    </div>

    <div className={styles.floor} aria-hidden="true">
      {atmosphereLayers.map((layer) => (
        <div className={styles[layer]} key={layer} />
      ))}
    </div>

    <div className={styles.grain} aria-hidden="true" />
  </>
);
