import styles from "./FeedState.module.css";

export function FeedState({
  title,
  description,
  actionLabel,
  onAction,
  tone = "empty",
}) {
  return (
    <div
      className={`${styles.state} ${tone === "error" ? styles.error : ""}`}
      role={tone === "error" ? "alert" : "status"}
    >
      <h3>{title}</h3>
      <p>{description}</p>
      {actionLabel && onAction ? (
        <button type="button" className={styles.action} onClick={onAction}>
          {actionLabel}
        </button>
      ) : null}
    </div>
  );
}
