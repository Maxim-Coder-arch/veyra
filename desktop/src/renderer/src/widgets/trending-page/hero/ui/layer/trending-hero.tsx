import { Image } from "@/shared/ui/image";

import styles from "../styles/trending-hero.module.scss";

export function TrendingHero() {
  return (
    <section aria-labelledby="trending-title" className={styles.hero}>
      <div aria-hidden="true" className={styles.media}>
        <Image
          alt=""
          className={styles.image}
          fill
          priority
          sizes="100vw"
          src="/media/after-dark.webp"
        />

        <span className={styles.fade} />
      </div>

      <div className={styles.content}>
        <p className={styles.kicker}>Discover your next favorite</p>

        <h1 className={styles.title} id="trending-title">
          Открой для себя новое
        </h1>

        <p className={styles.description}>
          Самое заметное за неделю: новые маршруты, городские истории и кадры,
          которые набирают обороты прямо сейчас.
        </p>
      </div>
    </section>
  );
}
