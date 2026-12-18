import { ArrowLeft, ArrowUpRight, AudioLines, Play } from "lucide-react";

import { Image } from "@/shared/ui/image";
import { Link } from "@/shared/ui/link";
import { FeedShell } from "@/widgets/main-page/feed-shell";

import styles from "@/app/styles/scss/not-found.module.scss";

export function NotFoundPage() {
  return (
    <FeedShell>
      <main className={styles["root"]}>
        <div aria-hidden="true" className={styles["media"]}>
          <Image
            alt=""
            className={styles["image"]}
            fill
            priority
            sizes="100vw"
            src="/media/after-dark.webp"
          />
        </div>

        <header className={styles["topbar"]}>
          <Link aria-label="Veyra — на главную" className={styles["brand"]} href="/">
            <span className={styles["brandIcon"]}>
              <AudioLines aria-hidden="true" />
            </span>
            Veyra
          </Link>

          <span className={styles["edition"]}>Видеоплатформа</span>
        </header>

        <section aria-labelledby="not-found-title" className={styles["content"]}>
          <div className={styles["copy"]}>
            <p className={styles["kicker"]}>Ошибка воспроизведения</p>

            <h1 className={styles["heading"]} id="not-found-title">
              Страница не найдена
            </h1>

            <p className={styles["description"]}>
              Ссылка устарела или адрес введён с ошибкой. Вернись к подборкам —
              там всё ещё идёт.
            </p>

            <div className={styles["actions"]}>
              <Link className={styles["primary"]} href="/">
                <ArrowLeft aria-hidden="true" />
                Вернуться на главную
              </Link>

              <Link className={styles["secondary"]} href="/tranding">
                Смотреть тренды
                <ArrowUpRight aria-hidden="true" />
              </Link>
            </div>
          </div>

          <div aria-hidden="true" className={styles["art"]}>
            <div className={styles["code"]}>
              <span className={styles["digit"]}>4</span>
              <span className={styles["frame"]}>
                <Play fill="currentColor" strokeWidth={0} />
              </span>
              <span className={styles["digit"]}>4</span>
            </div>

            <p className={styles["caption"]}>
              <span>Кадр не найден</span>
              <span>00:00 / 04:04</span>
            </p>
          </div>
        </section>

        <footer className={styles["footer"]}>
          <span>Veyra — видеоплатформа</span>
          <span>404 · страница недоступна</span>
        </footer>
      </main>
    </FeedShell>
  );
}
