import { AnimatePresence, motion } from "framer-motion";

import { useAppReducedMotion } from "@/shared/model/appearance";
import { motionDuration, motionEase } from "@/shared/config/motion";

import { useRouteLoader } from "../../../hooks/use-route-loader";

import styles from "../../styles/route-loader.module.scss";

export const RouteProgress = () => {
  const visible = useRouteLoader();
  const reducedMotion = useAppReducedMotion();

  return (
    <>
      <p className={styles.announcer} role="status">
        {visible ? "Загрузка страницы…" : ""}
      </p>

      <AnimatePresence>
        {visible && (
          <motion.div
            animate={{ opacity: 1 }}
            aria-hidden="true"
            className={styles.progress}
            exit={{ opacity: 0 }}
            initial={reducedMotion ? false : { opacity: 0 }}
            transition={{ duration: reducedMotion ? 0 : motionDuration.fast, ease: motionEase.out }}
          >
            {reducedMotion ? (
              <span className={styles.staticLine} />
            ) : (
              <motion.span
                animate={{ x: ["-100%", "100%"] }}
                className={styles.line}
                transition={{ duration: motionDuration.ambient, ease: "linear", repeat: Infinity }}
              />
            )}
          </motion.div>
        )}
      </AnimatePresence>
    </>
  );
};
