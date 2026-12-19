import { ThumbsDown, ThumbsUp } from "lucide-react";

import styles from "./reaction-buttons.module.scss";

const number = new Intl.NumberFormat("ru");

export function ReactionButtons({ current, likes, dislikes, disabled, onChoose, stacked = false }: {
  current: boolean | null;
  likes: number;
  dislikes: number;
  disabled: boolean;
  stacked?: boolean;
  onChoose: (choice: boolean) => void;
}) {
  return (
    <div aria-label="Реакции" className={styles.group} data-stacked={stacked || undefined} role="group">
      <button aria-label={`Нравится: ${number.format(likes)}`} aria-pressed={current === true}
        disabled={disabled} onClick={() => onChoose(true)} type="button">
        <ThumbsUp aria-hidden="true" /> {number.format(likes)}
      </button>
      <button aria-label={`Не нравится: ${number.format(dislikes)}`} aria-pressed={current === false}
        disabled={disabled} onClick={() => onChoose(false)} type="button">
        <ThumbsDown aria-hidden="true" /> {number.format(dislikes)}
      </button>
    </div>
  );
}
