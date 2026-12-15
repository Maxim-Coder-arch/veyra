import Link from "next/link";

import styles from "../app/styles/scss/not-found.module.scss";

export default function NotFound() {
    return (
        <section className={styles.page}>
            <p className={styles.code}>404</p>
            <h1 className={styles.title}>Страница не найдена</h1>
            <p className={styles.text}>
                Ссылка устарела или адрес введён с ошибкой.
            </p>
            <Link className={styles.action} href="/">
                Вернуться на главную
            </Link>
        </section>
    );
}