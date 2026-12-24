"use client";

import { useQuery } from "@tanstack/react-query";
import { Bell, Ellipsis, Link2, UserRound } from "lucide-react";
import Link from "next/link";

import { useChannelSubscription } from "@/features/channel-subscription";
import { ChannelLink } from "@/shared/ui/channel-link";
import { useRef, useState } from "react";

import { channelOptions, useChannelImage } from "@/entities/channel";
import type { WatchPageResponse } from "@/entities/video";
import { useWatchReaction } from "@/features/watch-actions/use-watch-actions";
import { Modal } from "@/shared/ui/modal";
import { ReactionButtons } from "@/shared/ui/reaction-buttons";

import styles from "../styles/video-page.module.scss";

const number = new Intl.NumberFormat("ru");
const date = new Intl.DateTimeFormat("ru", { dateStyle: "long", timeZone: "UTC" });
const descriptionPreviewLimit = 160;

export function WatchVideoDetails({ page, viewerId }: { page: WatchPageResponse; viewerId: string | null }) {
  const { video, channel } = page;
  const avatar = useChannelImage(channel.channelAvatarUrl);
  const ownChannel = useQuery(channelOptions(viewerId ?? ""));
  const subscription = useChannelSubscription(channel.channelId, viewerId, channel.isSubscribedByCurrentUser);
  const reaction = useWatchReaction(page, viewerId);
  const [copied, setCopied] = useState(false);
  const [manualLink, setManualLink] = useState("");
  const [expanded, setExpanded] = useState(false);
  const menu = useRef<HTMLDetailsElement>(null);
  const text = video.description.trim();
  const flat = text.replace(/\s+/g, " ");
  const compact = flat.length > descriptionPreviewLimit || text.split("\n").length > 3;

  async function share() {
    const url = new URL(`/video/${encodeURIComponent(video.videoId)}`, window.location.origin).href;
    try {
      await navigator.clipboard.writeText(url);
      setCopied(true);
    } catch {
      setManualLink(url);
    }
  }

  return (
    <section aria-labelledby="watch-title" className={styles.details}>
      <h1 className={styles.title} id="watch-title">{video.title}</h1>
      {channel.channelName && (
        <div className={styles.channel}>
          <div className={styles.identity}>
            <ChannelLink label={channel.channelName} className={styles.avatar} channelId={channel.channelId}>
              <UserRound aria-hidden="true" />
              {avatar && <img alt="" key={avatar} onError={(event) => { event.currentTarget.hidden = true; }} src={avatar} />}
            </ChannelLink>
            <div>
              <strong><ChannelLink channelId={channel.channelId}>{channel.channelName}</ChannelLink></strong>
              <span className={styles.muted}>Подписчики: {number.format(channel.subscribersCount)}</span>
            </div>
          </div>
          {viewerId ? ownChannel.data?.id !== channel.channelId && (
            <button aria-pressed={channel.isSubscribedByCurrentUser} className={styles.button}
              disabled={subscription.isPending || ownChannel.isPending}
              onClick={subscription.toggle} type="button">
              <Bell aria-hidden="true" />
              {channel.isSubscribedByCurrentUser ? "Вы подписаны" : "Подписаться"}
            </button>
          ) : <Link className={styles.button} href="/auth/login">Подписаться</Link>}
        </div>
      )}
      {subscription.isError && <p className={styles.error} role="alert">Не удалось обновить подписку.</p>}

      <div className={styles.actions}>
        <ReactionButtons current={page.currentUserReaction} likes={page.likesCount} dislikes={page.dislikesCount}
          disabled={!viewerId || reaction.isPending} onChoose={reaction.choose} />
        <div aria-label="Действия с видео" className={styles.secondaryActions} role="group">
          <button className={styles.button} onClick={() => void share()} type="button">
            <Link2 aria-hidden="true" /> {copied ? "Скопировано" : "Поделиться"}
          </button>
          <details className={styles.menu} ref={menu}>
            <summary aria-label="Ещё действия" className={styles.button}><Ellipsis aria-hidden="true" /></summary>
            <div className={styles.menuItems} onClick={() => { if (menu.current) menu.current.open = false; }}>
              <a href="#watch-description">О видео</a>
              <a href="#watch-comments">К комментариям</a>
            </div>
          </details>
        </div>
        {copied && <span className={styles.feedback} role="status">Ссылка скопирована</span>}
      </div>
      {reaction.isError && <p className={styles.error} role="alert">Не удалось обновить реакцию.</p>}

      <div className={styles.description} id="watch-description">
        <p className={styles.meta}>
          <span>Просмотры: {number.format(video.viewsCount)}</span>
          <time dateTime={video.publishedAt}>{date.format(new Date(video.publishedAt))}</time>
        </p>
        {text && <p id="watch-description-text">
          {compact && !expanded ? flat.slice(0, descriptionPreviewLimit).trimEnd() + (flat.length > descriptionPreviewLimit ? "…" : "") : text}
        </p>}
        {compact && <button aria-controls="watch-description-text" aria-expanded={expanded} className={styles.disclosure}
          onClick={() => setExpanded(!expanded)} type="button">
          {expanded ? "Свернуть" : "Показать полностью"}
        </button>}
      </div>
      {manualLink && <Modal onClose={() => setManualLink("")} open title="Ссылка на видео">
        <input aria-label="Ссылка на видео" className={styles.shareLink} onFocus={(event) => event.currentTarget.select()}
          readOnly value={manualLink} />
      </Modal>}
    </section>
  );
}
