import styles from "../styles/page-stab.module.scss";

interface PageStubProps {
    title: string;
}

export function PageStub({ title }: PageStubProps) {
    return (
        <section className={styles["page"]}>
            <h1 className={styles["title"]}>{title}</h1>
        </section>
    );
}