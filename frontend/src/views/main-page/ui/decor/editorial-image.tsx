import Image from "next/image";
import styles from "./editorial-image.module.scss";

export function EditorialImage({ src }: { src: string }) {
  return (
    <div aria-hidden="true" className={styles.image}>
      <Image alt="" fill sizes="100vw" src={src} />
    </div>
  );
}
