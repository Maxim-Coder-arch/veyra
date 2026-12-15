import { motion } from "framer-motion";

import type { LoaderLabelProps } from "../../../models/types";

import styles from "../../styles/route-loader.module.scss";

export function LoaderLabel({ label, variants }: LoaderLabelProps) {
  return (
    <motion.p className={styles.label} variants={variants}>
      {label}
    </motion.p>
  );
}