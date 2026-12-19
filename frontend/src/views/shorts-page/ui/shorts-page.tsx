"use client";

import { useQuery } from "@tanstack/react-query";
import { motion } from "framer-motion";
import { X, Zap } from "lucide-react";
import Link from "next/link";
import { useEffect, useRef, useState } from "react";

import { watchVideoOptions } from "@/entities/video";
import { motionDuration, motionOffset } from "@/shared/config/motion";
import { useAppReducedMotion } from "@/shared/model/appearance/use-app-reduced-motion";
import { useCurrentUser } from "@/shared/model/auth";
import { Skeleton } from "@/shared/ui/skeleton";
import { WatchComments } from "@/widgets/watch-comments";

import { useShortsFeed } from "../model/use-shorts-feed";
import { ShortsInfo } from "./shorts-info";
import { ShortsMedia, ShortsStage } from "./shorts-stage";
import styles from "./shorts-page.module.scss";

const NEIGHBOR_STALE_MS = 20_000;
const POSITION_HISTORY_SIZE = 8;

export function ShortsPage({ entryId }: { entryId?: string }) {
  const viewer = useCurrentUser();
  const viewerId = viewer.data?.id ?? null;

  if (viewer.isPending) return <ShortsState loading />;

  return <ShortsExperience entryId={entryId} key={viewerId ?? "guest"} viewerId={viewerId} />;
}

function ShortsExperience({ entryId, viewerId }: { entryId?: string; viewerId: string | null }) {
  const { activeId, nextId, hasPrevious, feed, move } = useShortsFeed(entryId, viewerId);
  const watch = useQuery({ ...watchVideoOptions(activeId ?? "", viewerId), enabled: Boolean(activeId), staleTime: NEIGHBOR_STALE_MS });
  const page = watch.data?.video.contentType === "Short" ? watch.data : undefined;
  useQuery({ ...watchVideoOptions(nextId ?? "", viewerId), enabled: Boolean(page && nextId), staleTime: NEIGHBOR_STALE_MS });

  const positions = useRef(new Map<string, number>());
  const [direction, setDirection] = useState<-1 | 1>(1);
  const [openFor, setOpenFor] = useState<string>();
  const open = Boolean(activeId && openFor === activeId);
  const commentsButton = useRef<HTMLButtonElement>(null);
  const closeButton = useRef<HTMLButtonElement>(null);
  const reduced = useAppReducedMotion();

  useEffect(() => { if (open) closeButton.current?.focus(); }, [open]);

  function closeComments() {
    setOpenFor(undefined);
    commentsButton.current?.focus();
  }

  function navigate(step: -1 | 1) {
    setDirection(step);
    setOpenFor(undefined);
    move(step);
  }

  function savePosition(id: string, time: number) {
    const history = positions.current;
    history.delete(id);
    history.set(id, time);
    if (history.size > POSITION_HISTORY_SIZE) {
      const oldest = history.keys().next().value;
      if (oldest) history.delete(oldest);
    }
  }

  if (!activeId) {
    if (feed.isPending) return <ShortsState loading />;
    if (feed.isError) return <ShortsState message="Не удалось загрузить Shorts" retry={() => void feed.refetch()} />;
    return <ShortsState empty message="В ленте пока нет Shorts" />;
  }

  const nextAvailable = Boolean(nextId || feed.hasNextPage);
  const feedProblem = !nextId && (feed.isFetchNextPageError || (!feed.data && feed.isError));

  return (
    <div className={styles.mode}>
      <ShortsStage commentsButton={commentsButton} commentsOpen={open} direction={direction}
        hasPrevious={hasPrevious} move={navigate} nextAvailable={nextAvailable}
        onComments={() => setOpenFor(activeId)} page={page} viewerId={viewerId}>
        {page ? (
          <ShortsMedia key={activeId} onPositionSaved={(time) => savePosition(activeId, time)} page={page}
            startAt={positions.current.get(activeId) ?? 0} viewerId={viewerId} />
        ) : watch.isPending ? (
          <Skeleton aria-label="Загружаем Short" className={styles.placeholder} />
        ) : (
          <ShortsState message={watch.isError ? "Не удалось открыть Short" : "Это видео не относится к Shorts"}
            retry={watch.isError ? () => void watch.refetch() : undefined} />
        )}
      </ShortsStage>

      {page ? <ShortsInfo key={activeId} page={page} viewerId={viewerId} /> :
        <div className={styles.info}>{watch.isPending && <Skeleton className={styles.line} />}</div>}

      <aside className={styles.comments} data-open={open || undefined} data-shorts-comments id="shorts-comments"
        onKeyDown={(event) => {
          if (open && event.key === "Escape") { event.preventDefault(); closeComments(); }
        }}>
        <motion.div animate={open && !reduced ? { opacity: [0, 1], y: [motionOffset.md, 0] } : { opacity: 1, y: 0 }}
          className={styles.commentsInner} initial={false}
          transition={{ duration: reduced ? 0 : motionDuration.fast }}>
          <button aria-label="Закрыть комментарии" className={`${styles.button} ${styles.closeComments}`}
            onClick={closeComments} ref={closeButton} type="button"><X aria-hidden="true" /></button>
          {page ? <WatchComments count={page.commentsCount} key={activeId} panel videoId={activeId} viewerId={viewerId} /> :
            <div className={styles.commentPlaceholder}>
              <h2>Комментарии</h2>
              {watch.isPending ? <Skeleton className={styles.line} /> : <p>Обсуждение недоступно.</p>}
            </div>}
        </motion.div>
      </aside>

      {feedProblem && <div className={styles.feedNotice}>
        <span role="alert">Не удалось загрузить следующие Shorts.</span>
        <button className={styles.button} onClick={() => void (
          feed.data ? feed.fetchNextPage({ cancelRefetch: false }) : feed.refetch()
        )} type="button">Повторить</button>
      </div>}
      {!nextId && feed.isFetchingNextPage && <p className={styles.feedNotice} role="status">Загружаем следующие Shorts…</p>}
    </div>
  );
}

function ShortsState({ message, retry, loading, empty }: { message?: string; retry?: () => void; loading?: boolean; empty?: boolean }) {
  return (
    <div className={styles.state} role={retry ? "alert" : "status"}>
      {loading ? <Skeleton aria-label="Загрузка Shorts" className={styles.stateSkeleton} /> : <>
        <Zap aria-hidden="true" />
        <p>{message}</p>
        {retry ? <button className={styles.button} onClick={retry} type="button">Повторить</button> :
          <Link className={styles.button} href={empty ? "/" : "/shorts"}>{empty ? "На главную" : "К ленте Shorts"}</Link>}
      </>}
    </div>
  );
}
