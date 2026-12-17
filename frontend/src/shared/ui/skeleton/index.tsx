import styles from "./skeleton.module.scss";

export function Skeleton({ className }: { className?: string }) {
  return <div aria-hidden="true" className={className ? `${styles.block} ${className}` : styles.block} />;
}
