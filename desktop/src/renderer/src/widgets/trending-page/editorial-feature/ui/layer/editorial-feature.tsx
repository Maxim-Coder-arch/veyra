import { Image } from "@/shared/ui/image";

import type { EditorialFeatureProps } from "../../model/types";

import { EditorialCollectionItem } from "./components/editorial-collection-item";

import styles from "../styles/editorial-feature.module.scss";

export function EditorialFeature({
  id,
  eyebrow,
  title,
  description,
  image,
  videos,
  reverse,
}: EditorialFeatureProps) {
  return (
    <section
      aria-labelledby={`${id}-title`}
      className={styles.feature}
      data-reverse={reverse ? "true" : undefined}
    >
      <div className={styles.visual}>
        <Image
          alt=""
          className={styles.image}
          fill
          sizes="(min-width: 1024px) 50vw, 100vw"
          src={image}
        />

        <div className={styles.caption}>
          <p className={styles.eyebrow}>{eyebrow}</p>

          <h2 className={styles.title} id={`${id}-title`}>
            {title}
          </h2>

          <p className={styles.description}>{description}</p>
        </div>
      </div>

      <div className={styles.collection}>
        <p className={styles.collectionLabel}>В подборке</p>

        <ul className={styles.list}>
          {videos.map((video) => (
            <li key={video.id}>
              <EditorialCollectionItem video={video} />
            </li>
          ))}
        </ul>
      </div>
    </section>
  );
}
