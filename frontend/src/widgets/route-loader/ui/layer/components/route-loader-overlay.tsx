import { AnimatePresence, motion } from "framer-motion";

import { useLoaderVariants } from "../../../hooks/use-loader-variants";
import { useRouteLoader } from "../../../hooks/use-route-loader";

import { LoaderLabel } from "./loader-label";
import { LoaderWave } from "./loader-wave";

import styles from "../../styles/route-loader.module.scss";

export function RouteLoaderOverlay() {
  const { visible, label } = useRouteLoader();
  const variants = useLoaderVariants();

  return (
    <>
      <p className={styles.announcer} role="status" aria-live="polite">
        {visible ? `Загрузка: ${label}` : ""}
      </p>

      <AnimatePresence>
        {visible && (
          <motion.div
            key="route-loader"
            className={styles.overlay}
            variants={variants.overlay}
            initial="hidden"
            animate="visible"
            exit="exit"
            aria-hidden="true"
          >
            <LoaderWave variants={variants.bar} />
            <LoaderLabel label={label} variants={variants.label} />
          </motion.div>
        )}
      </AnimatePresence>
    </>
  );
}