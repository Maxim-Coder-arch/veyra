import styles from "./skeleton.module.scss";

export const Skeleton = ({ className }: { className?: string }) => (
  <div aria-hidden="true" className={className ? `${styles.block} ${className}` : styles.block} />
);
