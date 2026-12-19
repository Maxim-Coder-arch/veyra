"use client";

import { motion } from "framer-motion";
import { ChevronDown, ChevronUp, MessageCircle } from "lucide-react";
import { useRef, useState, type ReactNode, type RefObject } from "react";

import { useWatchPoster, type WatchPageResponse } from "@/entities/video";
import { SessionPlayer } from "@/features/video-playback";
import { motionDuration, motionEase, motionOffset } from "@/shared/config/motion";
import { useAppReducedMotion } from "@/shared/model/appearance/use-app-reduced-motion";

import { useShortsNavigation } from "../model/use-shorts-navigation";
import { ShortsActions } from "./shorts-actions";
import styles from "./shorts-page.module.scss";

export function ShortsStage({
  children, commentsButton, commentsOpen, hasPrevious, nextAvailable, move, onComments, page, viewerId, direction,
}: {
  children: ReactNode;
  commentsButton: RefObject<HTMLButtonElement | null>;
  commentsOpen: boolean;
  hasPrevious: boolean;
  nextAvailable: boolean;
  move: (direction: -1 | 1) => void;
  onComments: () => void;
  page: WatchPageResponse | undefined;
  viewerId: string | null;
  direction: -1 | 1;
}) {
  const stage = useRef<HTMLElement>(null);
  const swipe = useShortsNavigation(stage, move, commentsOpen);
  const reduced = useAppReducedMotion();

  return (
    <section aria-label="Лента Shorts" className={styles.stage} ref={stage} {...swipe}>
      <div className={styles.screen}>
        <motion.div animate={{ opacity: 1, y: 0 }} className={styles.screenContent}
          initial={reduced ? false : { opacity: 0, y: direction * motionOffset.md }}
          key={page?.video.videoId ?? "pending"}
          transition={{ duration: reduced ? 0 : motionDuration.normal, ease: motionEase.out }}>
          {children}
          {page && <ShortsActions page={page} viewerId={viewerId} />}
        </motion.div>
        {page && <button aria-controls="shorts-comments" aria-expanded={commentsOpen} aria-label="Открыть комментарии"
          className={`${styles.button} ${styles.openComments}`} onClick={onComments} ref={commentsButton} type="button">
          <MessageCircle aria-hidden="true" /> {page.commentsCount}
        </button>}
      </div>

      <nav aria-label="Переключение Shorts" className={styles.navigation}>
        <button aria-label="Предыдущий Short" className={styles.button} disabled={!hasPrevious}
          onClick={() => move(-1)} type="button"><ChevronUp aria-hidden="true" /></button>
        <button aria-label="Следующий Short" className={styles.button} disabled={!nextAvailable}
          onClick={() => move(1)} type="button"><ChevronDown aria-hidden="true" /></button>
      </nav>
    </section>
  );
}

export function ShortsMedia({ page, viewerId, startAt, onPositionSaved }: {
  page: WatchPageResponse;
  viewerId: string | null;
  startAt: number;
  onPositionSaved: (time: number) => void;
}) {
  const { video } = page;
  const poster = useWatchPoster(video.thumbnailUrl, viewerId);
  const [initialPosition] = useState(startAt);

  return <SessionPlayer id={video.videoId} onPositionSaved={onPositionSaved} poster={poster} source="Feed"
    startAt={initialPosition} title={video.title} variant="shorts" viewerId={viewerId} />;
}
