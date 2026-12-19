import { AnimatePresence, motion } from "framer-motion";
import { FastForward, Rewind } from "lucide-react";

import { motionDuration, motionOffset } from "@/shared/config/motion";

import styles from "./video-player.module.scss";

const distance = new Intl.NumberFormat("ru", { maximumFractionDigits: 1 });

export interface SeekFeedback {
  amount: number;
  sequence: number;
}

export function SeekOverlay({ visible, feedback, reduced, onSeek }: {
  visible: boolean;
  feedback: SeekFeedback | null;
  reduced: boolean;
  onSeek: (step: number) => void;
}) {
  const backward = feedback !== null && feedback.amount < 0;
  return (
    <div className={styles.seekOverlay} data-visible={visible}>
      <div className={styles.seekActions} aria-hidden={!visible || undefined} inert={!visible}>
        <button aria-label="Назад на 5 секунд" className={styles.glassButton}
          onClick={() => onSeek(-5)} title="Назад на 5 секунд" type="button">
          <Rewind aria-hidden="true" />
        </button>
        <button aria-label="Вперёд на 5 секунд" className={styles.glassButton}
          onClick={() => onSeek(5)} title="Вперёд на 5 секунд" type="button">
          <FastForward aria-hidden="true" />
        </button>
      </div>
      <AnimatePresence>
        {feedback && (
          <motion.output
            animate={{ opacity: 1, x: 0 }}
            className={styles.seekFeedback}
            data-direction={backward ? "backward" : "forward"}
            exit={{ opacity: 0 }}
            initial={{ opacity: 0, x: reduced ? 0 : backward ? motionOffset.sm : -motionOffset.sm }}
            transition={{ duration: reduced ? 0 : motionDuration.fast }}
          >
            {backward ? <Rewind aria-hidden="true" /> : <FastForward aria-hidden="true" />}
            <motion.span
              animate={{ opacity: 1, y: 0 }}
              initial={reduced ? false : { opacity: 0, y: motionOffset.xs }}
              key={feedback.sequence}
              transition={{ duration: motionDuration.fast }}
            >
              {backward ? "−" : "+"}{distance.format(Math.abs(feedback.amount))} с
            </motion.span>
          </motion.output>
        )}
      </AnimatePresence>
    </div>
  );
}
