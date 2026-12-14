import styles from "./FeedState.module.css";

type FeedStateProps = {
  title: string;
  description: string;
  actionLabel?: string;
  onAction?: () => void;
  tone?: "empty" | "error";
};

export function FeedState({
  title,
  description,
  actionLabel,
  onAction,
  tone = "empty",
}: FeedStateProps) {
  return (
    <div
      className={`${styles["state"]} ${tone === "error" ? styles["error"] : ""}`}
      role={tone === "error" ? "alert" : "status"}
    >
      <h3>{title}</h3>
      <p>{description}</p>
      {actionLabel && onAction ? (
        <button type="button" className={styles["action"]} onClick={onAction}>
          {actionLabel}
        </button>
      ) : null}
    </div>
  );
}
