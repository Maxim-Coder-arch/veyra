import { ArrowDown, ArrowUpRight } from "lucide-react";
import Link from "next/link";

import { DevicePreview } from "./components/device-preview";
import styles from "../styles/download-hero.module.scss";

export function DownloadHero() {
  return (
    <section aria-labelledby="download-title" className={styles.hero}>
      <div className={styles.content}>
        <h1 className={styles.title} id="download-title">Veyra на любом экране</h1>
        <p className={styles.description}>Смотри видео и Shorts на компьютере, телефоне или планшете.</p>
        <div className={styles.actions}>
          <a className={styles.primary} href="#platforms-title">
            Выбрать платформу <ArrowDown aria-hidden="true" />
          </a>
          <Link className={styles.secondary} href="/">
            Открыть в браузере <ArrowUpRight aria-hidden="true" />
          </Link>
        </div>
      </div>
      <DevicePreview />
    </section>
  );
}
