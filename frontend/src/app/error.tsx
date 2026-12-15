"use client";

import styles from "../app/styles/scss/not-found.module.scss";

export default function ErrorPage({
    error,
    reset,
}: {
    error: Error & { digest?: string };
    reset: () => void;
}) {
    return (
        <section className={styles.page}>
            <h1 className={styles.title}>Не удалось загрузить страницу</h1>
            <p className={styles.text}>
                Попробуйте повторить запрос ещё раз.
            </p>
            {error.digest && (
                <p className={styles.text}>Код ошибки: {error.digest}</p>
            )}
            <button className={styles.action} onClick={reset} type="button">
                Повторить
            </button>
        </section>
    );
}