"use client";

import { Link2, LogIn } from "lucide-react";
import Link from "next/link";
import { useState } from "react";

import type { WatchPageResponse } from "@/entities/video";
import { useWatchReaction } from "@/features/watch-actions/use-watch-actions";
import { Modal } from "@/shared/ui/modal";
import { ReactionButtons } from "@/shared/ui/reaction-buttons";

import styles from "./shorts-page.module.scss";

export function ShortsActions({ page, viewerId }: { page: WatchPageResponse; viewerId: string | null }) {
  const reaction = useWatchReaction(page, viewerId);
  const [copied, setCopied] = useState(false);
  const [manualLink, setManualLink] = useState("");

  async function share() {
    const link = new URL(`/shorts/${encodeURIComponent(page.video.videoId)}`, window.location.origin).href;
    try {
      await navigator.clipboard.writeText(link);
      setCopied(true);
    } catch {
      setManualLink(link);
    }
  }

  return (
    <div className={styles.actions}>
      <ReactionButtons current={page.currentUserReaction} likes={page.likesCount} dislikes={page.dislikesCount}
        disabled={!viewerId || reaction.isPending} onChoose={reaction.choose} stacked />
      {!viewerId && <Link aria-label="Войдите, чтобы оставить реакцию" className={styles.button} href="/auth/login">
        <LogIn aria-hidden="true" />
      </Link>}
      <button aria-label="Поделиться" className={styles.button} onClick={() => void share()} type="button">
        <Link2 aria-hidden="true" />
      </button>
      {copied && <span className={styles.actionNotice} role="status">Ссылка скопирована</span>}
      {reaction.isError && <span className={styles.actionNotice} role="alert">Не удалось обновить реакцию.</span>}
      {manualLink && <Modal onClose={() => setManualLink("")} open title="Ссылка на Short">
        <input aria-label="Ссылка на Short" className={styles.shareLink}
          onFocus={(event) => event.currentTarget.select()} readOnly value={manualLink} />
      </Modal>}
    </div>
  );
}
