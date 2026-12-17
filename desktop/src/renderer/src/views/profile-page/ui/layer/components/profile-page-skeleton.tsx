import { Skeleton } from "@/shared/ui/skeleton";

import styles from "../../styles/profile-page.module.scss";

export function ProfilePageSkeleton() {
  return (
    <div aria-busy="true" aria-label="Загрузка профиля" className={styles.page} role="status">
      <div className={styles.profileHeader}>
        <div className={styles.avatarRow}>
          <div className={styles.identity}>
            <Skeleton className={styles.avatarFrame} />
            <div className={styles.identityText}>
              <Skeleton className={styles.hintPlaceholder} />
              <Skeleton className={styles.namePlaceholder} />
              <Skeleton className={styles.hintPlaceholder} />
            </div>
          </div>
          <div className={styles.avatarControls}>
            <Skeleton className={styles.buttonPlaceholder} />
            <Skeleton className={styles.hintPlaceholder} />
          </div>
        </div>
      </div>

      <div className={styles.details}>
        <div className={styles.card}>
          <Skeleton className={styles.headingPlaceholder} />
          <div className={styles.fields}>
            <div className={styles.field}>
              <Skeleton className={styles.hintPlaceholder} />
              <Skeleton className={styles.inputPlaceholder} />
            </div>
            <div className={styles.field}>
              <Skeleton className={styles.hintPlaceholder} />
              <Skeleton className={styles.inputPlaceholder} />
            </div>
            <div className={`${styles.field} ${styles.fieldFull}`}>
              <Skeleton className={styles.hintPlaceholder} />
              <Skeleton className={styles.descriptionPlaceholder} />
            </div>
          </div>
          <div className={styles.formFooter}>
            <Skeleton className={styles.buttonPlaceholder} />
          </div>
        </div>

        <div className={styles.card}>
          <Skeleton className={styles.headingPlaceholder} />
          <div className={styles.accountList}>
            <div className={styles.accountItem}>
              <Skeleton className={styles.hintPlaceholder} />
              <Skeleton className={styles.headingPlaceholder} />
            </div>
            <div className={styles.accountItem}>
              <Skeleton className={styles.hintPlaceholder} />
              <Skeleton className={styles.headingPlaceholder} />
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}
