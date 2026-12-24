import { ArrowUpRight, Grip, X } from "lucide-react";
import Link from "next/link";
import type { ComponentProps } from "react";

import styles from "./video-player.module.scss";

type Corner = "top-left" | "top-right" | "bottom-left" | "bottom-right";

type DragEvents = Pick<ComponentProps<"button">,
  "onPointerDown" | "onPointerMove" | "onPointerUp" | "onPointerCancel" | "onLostPointerCapture"
>;

export function MiniPlayerControls({ href, onClose, currentCorner, onCorner, ...drag }: DragEvents & {
  href: string;
  onClose: () => void;
  currentCorner: () => Corner;
  onCorner: (corner: Corner) => void;
}) {
  return (
    <div className={styles.miniBar}>
      <button {...drag} aria-label="Переместить мини-плеер стрелками или перетаскиванием"
        className={`${styles.glassButton} ${styles.dragHandle}`}
        onKeyDown={(event) => {
          const corner = currentCorner();
          const vertical = corner.startsWith("top") ? "top" : "bottom";
          const horizontal = corner.endsWith("left") ? "left" : "right";
          const target = {
            ArrowLeft: `${vertical}-left`,
            ArrowRight: `${vertical}-right`,
            ArrowUp: `top-${horizontal}`,
            ArrowDown: `bottom-${horizontal}`,
          } as const;
          switch (event.key) {
            case "ArrowLeft":
            case "ArrowRight":
            case "ArrowUp":
            case "ArrowDown":
              event.preventDefault();
              onCorner(target[event.key]);
          }
        }} title="Перетащить в другой угол" type="button"><Grip aria-hidden="true" /></button>
      <Link aria-label="Вернуться к видео" className={styles.glassButton} href={href} title="Вернуться к видео">
        <ArrowUpRight aria-hidden="true" />
      </Link>
      <button aria-label="Закрыть мини-плеер" className={styles.glassButton} onClick={onClose}
        title="Закрыть мини-плеер" type="button"><X aria-hidden="true" /></button>
    </div>
  );
}
