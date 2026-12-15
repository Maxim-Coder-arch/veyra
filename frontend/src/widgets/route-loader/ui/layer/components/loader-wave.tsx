import { motion } from "framer-motion";

import { loaderBars } from "../../../models/loader.data";
import type { LoaderWaveProps } from "../../../models/types";

import styles from "../../styles/route-loader.module.scss";

export function LoaderWave({ variants }: LoaderWaveProps) {
  return (
    <div className={styles.wave}>
      {loaderBars.map((bar) => (
        <motion.span
          key={bar.id}
          className={styles.bar}
          custom={bar}
          variants={variants}
        />
      ))}
    </div>
  );
}