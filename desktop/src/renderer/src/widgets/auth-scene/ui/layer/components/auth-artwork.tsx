import { motion, useReducedMotion } from "framer-motion";

import { Image } from "@/shared/ui/image";

import { motionDuration, motionEase, motionOffset } from "@/shared/config/motion";

import styles from "../../styles/auth-scene.module.scss";

export const AuthArtwork = () => {
  const reducedMotion = useReducedMotion();

  return (
    <motion.figure
      className={styles.artwork}
      initial={reducedMotion ? false : { opacity: 0, clipPath: "inset(0 100% 0 0)" }}
      animate={{ opacity: 1, clipPath: "inset(0 0% 0 0)" }}
      transition={{ duration: reducedMotion ? 0 : motionDuration.slower, ease: motionEase.smooth }}
    >
      <Image alt="" fill preload sizes="(min-width: 1024px) 57vw, 100vw" src="/media/after-dark.webp" />
      <motion.figcaption
        className={styles.caption}
        initial={reducedMotion ? false : { opacity: 0, y: motionOffset.md }}
        animate={{ opacity: 1, y: 0 }}
        transition={{
          duration: reducedMotion ? 0 : motionDuration.medium,
          delay: reducedMotion ? 0 : motionDuration.normal,
        }}
      >
        <p>Ночной город</p>
        <span>Марк Левин</span>
      </motion.figcaption>
    </motion.figure>
  );
};
