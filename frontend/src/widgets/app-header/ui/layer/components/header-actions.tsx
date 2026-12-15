import Link from "next/link";

import { Bell, Upload } from "lucide-react";

import styles from "../../styles/app-header.module.scss";

export const HeaderActions = () => (
  <div className={styles.actions}>
    <Link
      aria-label="Загрузить видео"
      className={styles.actionIcon}
      href="/studio"
    >
      <Upload aria-hidden="true" />
    </Link>

    <Link
      aria-label="Уведомления"
      className={styles.actionIcon}
      href="/notifications"
    >
      <Bell aria-hidden="true" />
    </Link>

    <span aria-hidden="true" className={styles.divider} />

    <Link className={styles.register} href="/auth/register">
      Зарегистрироваться
    </Link>

    <Link className={styles.login} href="/auth/login">
      Войти
    </Link>
  </div>
);