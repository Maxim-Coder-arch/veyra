"use client";

import { useQuery } from "@tanstack/react-query";
import { AnimatePresence, motion } from "framer-motion";
import { Bell, UserRound } from "lucide-react";
import Link from "next/link";

import { useChannelSubscription } from "@/features/channel-subscription";
import { ChannelLink } from "@/shared/ui/channel-link";
import { useState } from "react";

import { channelOptions, useChannelImage } from "@/entities/channel";
import type { WatchPageResponse } from "@/entities/video";

import { motionDuration } from "@/shared/config/motion";
import { useAppReducedMotion } from "@/shared/model/appearance/use-app-reduced-motion";

import styles from "./shorts-page.module.scss";

const number = new Intl.NumberFormat("ru");
const date = new Intl.DateTimeFormat("ru", { dateStyle: "medium", timeZone: "UTC" });
const DESCRIPTION_PREVIEW_LIMIT = 140;

export function ShortsInfo({ page, viewerId }: { page: WatchPageResponse; viewerId: string | null }) {
  const { video } = page;
  const [expanded, setExpanded] = useState(false);
  const reduce = useAppReducedMotion();
  const description = video.description.trim();
  const plain = description.replace(/\s+/g, " ");
  const canExpand = plain.length > DESCRIPTION_PREVIEW_LIMIT || description.includes("\n");

  return (
    <section aria-labelledby="short-title" className={styles.info}>
      <div className={styles.copy}>
        <h1 id="short-title">{video.title}</h1>
        <p className={styles.meta}>
          <span>Просмотры: {number.format(video.viewsCount)}</span>
          <time dateTime={video.publishedAt}>{date.format(new Date(video.publishedAt))}</time>
        </p>
        {description && <div>
          <div className={styles.description} id="short-description">
            <AnimatePresence initial={false} mode="wait">
              <motion.p animate={{ opacity: 1 }} exit={{ opacity: 0 }} initial={{ opacity: 0 }}
                key={expanded ? "full" : "preview"} transition={{ duration: reduce ? 0 : motionDuration.fast }}>
                {canExpand && !expanded
                  ? plain.slice(0, DESCRIPTION_PREVIEW_LIMIT).trimEnd() + (plain.length > DESCRIPTION_PREVIEW_LIMIT ? "…" : "")
                  : description}
              </motion.p>
            </AnimatePresence>
          </div>
          {canExpand && <button aria-controls="short-description" aria-expanded={expanded}
            className={styles.textButton} onClick={() => setExpanded(!expanded)} type="button">
            {expanded ? "Свернуть" : "Показать полностью"}
          </button>}
        </div>}
      </div>
      <ShortsChannel page={page} viewerId={viewerId} />
    </section>
  );
}

function ShortsChannel({ page, viewerId }: { page: WatchPageResponse; viewerId: string | null }) {
  const { channel } = page;
  const avatar = useChannelImage(channel.channelAvatarUrl);
  const ownChannel = useQuery(channelOptions(viewerId ?? ""));
  const subscription = useChannelSubscription(channel.channelId, viewerId, channel.isSubscribedByCurrentUser);

  return (
    <div className={styles.channel}>
      <div className={styles.identity}>
        <ChannelLink label={channel.channelName} className={styles.avatar} channelId={channel.channelId}>
          <UserRound aria-hidden="true" />
          {avatar && <img alt="" key={avatar} onError={(event) => { event.currentTarget.hidden = true; }} src={avatar} />}
        </ChannelLink>
        <div>
          <ChannelLink className={styles.channelName} channelId={channel.channelId}>{channel.channelName}</ChannelLink>
          <span className={styles.meta}>Подписчики: {number.format(channel.subscribersCount)}</span>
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
      {subscription.isError && <p className={styles.error} role="alert">Не удалось обновить подписку.</p>}
    </div>
  );
}
