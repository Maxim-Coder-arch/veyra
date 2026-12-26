import { videoCardTint } from "../../model/video-card-tint";
import styles from "../styles/video-card-hover.module.scss";

export function videoCardHover(videoId: string, className?: string) {
  return {
    className: className ? `${className} ${styles.surface}` : styles.surface,
    "data-video-tint": videoCardTint(videoId),
  };
}
