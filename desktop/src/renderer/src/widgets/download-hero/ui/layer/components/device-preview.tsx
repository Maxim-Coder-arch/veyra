import { motion, useReducedMotion } from "framer-motion";
import { AudioLines, Play } from "lucide-react";

import { Image } from "@/shared/ui/image";

import { motionDuration, motionEase, motionOffset } from "@/shared/config/motion";

import styles from "../../styles/download-hero.module.scss";

export const DevicePreview = () => {
  const reducedMotion = useReducedMotion();
  const transition = { duration: reducedMotion ? 0 : motionDuration.slow, ease: motionEase.smooth };

  return (
    <div aria-hidden="true" className={styles.visual}>
      <motion.div
        animate={{ y: reducedMotion ? 0 : [motionOffset.sm, 0] }}
        className={styles.monitor}
        initial={false}
        transition={transition}
      >
        <div className={styles.monitorTop}>
          <span className={styles.monitorBrand}>
            <AudioLines />
          </span>
        </div>
        <div className={styles.monitorScreen}>
          <Image alt="" fill preload sizes="(min-width: 1024px) 46vw, 88vw" src="/media/above-the-clouds.webp" />
          <span className={styles.play}>
            <Play />
          </span>
        </div>
      </motion.div>
      <motion.div
        animate={{ y: reducedMotion ? 0 : [motionOffset.md, 0] }}
        className={styles.phone}
        initial={false}
        transition={{ ...transition, delay: reducedMotion ? 0 : motionDuration.fast }}
      >
        <div className={styles.phoneScreen}>
          <Image alt="" fill sizes="(min-width: 1024px) 14vw, 23vw" src="/media/rain.webp" />
        </div>
      </motion.div>
    </div>
  );
};
