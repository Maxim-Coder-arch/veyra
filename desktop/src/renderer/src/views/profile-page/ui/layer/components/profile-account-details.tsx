import { CalendarDays, Mail } from "lucide-react";

import type { UserProfile } from "@/shared/model/profile";

import styles from "../../styles/profile-page.module.scss";

const createdAtFormatter = new Intl.DateTimeFormat("ru-RU", {
  day: "numeric",
  month: "long",
  year: "numeric",
  timeZone: "UTC",
});

export const ProfileAccountDetails = ({ profile }: { profile: UserProfile }) => {
  const createdAt = new Date(profile.createdAt);
  const isValidDate = !Number.isNaN(createdAt.getTime());

  return (
    <section aria-labelledby="profile-account-heading" className={styles["card"]}>
      <header className={styles["sectionHeading"]}>
        <h2 id="profile-account-heading">Аккаунт</h2>
      </header>

      <dl className={styles["accountList"]}>
        <div className={styles["accountItem"]}>
          <dt><Mail aria-hidden="true" /> Электронная почта</dt>
          <dd>{profile.email}</dd>
        </div>
        <div className={styles["accountItem"]}>
          <dt><CalendarDays aria-hidden="true" /> Дата регистрации</dt>
          <dd>
            {isValidDate ? (
              <time dateTime={createdAt.toISOString()}>{createdAtFormatter.format(createdAt)}</time>
            ) : profile.createdAt}
          </dd>
        </div>
      </dl>
    </section>
  );
};
