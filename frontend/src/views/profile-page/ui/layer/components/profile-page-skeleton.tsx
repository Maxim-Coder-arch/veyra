import { Skeleton } from "@/shared/ui/skeleton";

import styles from "../../styles/profile-page.module.scss";

import workspaceStyles from "../../styles/profile-workspace.module.scss";

export function ProfilePageSkeleton({ embedded = false }: { embedded?: boolean }) {
  if (!embedded) {
    return (
      <div aria-busy="true" aria-label="Загрузка профиля" className={workspaceStyles.page} role="status">
        <div className={workspaceStyles.hero}>
          <div className={workspaceStyles.heroTop}>
            <Skeleton className={workspaceStyles.avatarPlaceholder} />
            <div className={workspaceStyles.identity}>
              <Skeleton className={workspaceStyles.linePlaceholder} />
              <Skeleton className={workspaceStyles.titlePlaceholder} />
              <Skeleton className={workspaceStyles.linePlaceholder} />
            </div>
          </div>
        </div>
        {[3, 2].map((rows) => (
          <div className={workspaceStyles.section} key={rows}>
            <div className={workspaceStyles.sectionHeading}>
              <Skeleton className={workspaceStyles.valuePlaceholder} />
            </div>
            <div className={workspaceStyles.values}>
              {Array.from({ length: rows }, (_, index) => (
                <div key={index}>
                  <Skeleton className={workspaceStyles.linePlaceholder} />
                  <Skeleton className={workspaceStyles.valuePlaceholder} />
                </div>
              ))}
            </div>
          </div>
        ))}
      </div>
    );
  }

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
