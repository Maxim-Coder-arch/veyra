import { useLocation } from "react-router-dom";

import { Link } from "@/shared/ui/link";

import styles from "../styles/not-found-page.module.scss";

export function NotFoundPage() {
  const { pathname } = useLocation();

  return (
    <div className={styles.page}>
      <h1 className={styles.title}>Страница пока не перенесена</h1>
      <p className={styles.text}>
        Раздел «{pathname}» ещё не доступен в десктоп-приложении. Вернитесь на
        главную — остальные разделы подключим на следующих этапах.
      </p>
      <Link className={styles.button} href="/">
        На главную
      </Link>
    </div>
  );
}
