import Link from "next/link";

import { AudioLines, House } from "lucide-react";

import styles from "../../styles/app-header.module.scss";

export const HeaderHome = ({ watch = false }: { watch?: boolean }) => (
  <div className={styles.home}>
    <Link aria-label={watch ? "Veyra — главная" : "Главная"} href="/">
      {watch ? <AudioLines aria-hidden="true" /> : <House aria-hidden="true" />}
    </Link>
  </div>
);