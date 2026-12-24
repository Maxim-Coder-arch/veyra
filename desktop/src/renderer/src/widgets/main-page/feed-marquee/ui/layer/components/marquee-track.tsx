import { Asterisk } from "lucide-react";

import styles from "../../styles/feed-marquee.module.scss";

const copies = [0, 1, 2, 3];
const groups = [0, 1];

export const MarqueeTrack = ({ paused }: { paused: boolean }) => (
  <div aria-hidden="true" className={styles.viewport}>
    <div className={styles.track} data-paused={paused}>
      {groups.map((group) => (
        <div className={styles.group} key={group}>
          {copies.map((copy) => (
            <span className={styles.phrase} key={copy}>
              Смотри шире
              <Asterisk />
            </span>
          ))}
        </div>
      ))}
    </div>
  </div>
);