import { ApiError } from "@/shared/api/http";
import { Skeleton } from "@/shared/ui/skeleton";

import styles from "./workspace.module.scss";

export { styles as workspace };

export function WorkspaceLoading({ label, rows = 3 }: { label: string; rows?: number }) {
  return (
    <div aria-label={label} className={styles.loading} role="status">
      <Skeleton className={styles.loadingHeading} />
      {Array.from({ length: rows }, (_, index) => <Skeleton className={styles.loadingRow} key={index} />)}
    </div>
  );
}

export function WorkspaceError({ error, onRetry }: { error: unknown; onRetry: () => void }) {
  return (
    <div className={styles.state}>
      <p role="alert">{getErrorMessage(error)}</p>
      <button className={styles.button} onClick={onRetry} type="button">Повторить</button>
    </div>
  );
}

export function getErrorMessage(error: unknown) {
  return error instanceof ApiError && error.status < 500 && error.message.length <= 280 && !error.message.includes("<")
    ? error.message
    : "Не удалось выполнить запрос. Попробуйте ещё раз.";
}
