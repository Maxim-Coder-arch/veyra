import { DownloadHero } from "@/widgets/download-hero";
import { DownloadPlatforms } from "@/widgets/download-platforms";

import styles from "../styles/download-page.module.scss";

export const DownloadPage = () => (
  <div className={styles.page}>
    <DownloadHero />
    <DownloadPlatforms />
  </div>
);
