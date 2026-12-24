import { Image } from "@/shared/ui/image";

import styles from "../styles/editorial-image.module.scss";

export const EditorialImage = ({ src }: { src: string }) => {
  return (
    <div aria-hidden="true" className={styles.image}>
      <Image alt="" fill sizes="100vw" src={src} />
    </div>
  );
}