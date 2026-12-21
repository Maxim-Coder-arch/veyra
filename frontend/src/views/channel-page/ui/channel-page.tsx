"use client";

import { useQuery } from "@tanstack/react-query";
import Link from "next/link";

import { publicChannelOptions } from "@/entities/channel";
import { publicUserOptions } from "@/entities/user";
import { ApiError } from "@/shared/api/http";
import { channelPath } from "@/shared/config/navigation";
import { useCurrentUser } from "@/shared/model/auth";
import { Skeleton } from "@/shared/ui/skeleton";

import { ChannelAbout, ChannelHeader } from "./channel-header";
import { ChannelVideos } from "./channel-videos";
import styles from "./channel-page.module.scss";

const tabs = [
  { id: "home", label: "Главная", path: "" },
  { id: "videos", label: "Видео", path: "/videos" },
  { id: "shorts", label: "Shorts", path: "/shorts" },
  { id: "about", label: "О канале", path: "/about" },
] as const;

export function ChannelPage({ channelId, tab }: { channelId: string; tab: (typeof tabs)[number]["id"] }) {
  const auth = useCurrentUser();
  const viewerId = auth.data?.id ?? null;
  const channel = useQuery({ ...publicChannelOptions(channelId, viewerId), enabled: !auth.isPending });
  const owner = useQuery(publicUserOptions(channel.data?.userId ?? "", viewerId));
  const error = channel.error ?? owner.error;
  const notAvailable = error instanceof ApiError && error.status === 404;

  if (error) {
    return (
      <div className={styles.page}>
        <section className={styles.state} aria-labelledby="channel-error">
          <h1 id="channel-error">{notAvailable ? "Канал недоступен" : "Не удалось загрузить канал"}</h1>
          {notAvailable
            ? <Link className={styles.button} href="/">На главную</Link>
            : <button className={styles.button} type="button" onClick={() => {
              if (channel.isError) void channel.refetch();
              else void owner.refetch();
            }}>Повторить</button>}
        </section>
      </div>
    );
  }

  if (!channel.data || !owner.data) {
    return (
      <div aria-busy="true" aria-label="Загрузка канала" className={styles.page}>
        <Skeleton className={styles.banner} />
        <div className={styles.identity}>
          <Skeleton className={styles.avatar} />
          <div className={styles.loadingLines}>
            <Skeleton />
            <Skeleton />
          </div>
        </div>
      </div>
    );
  }

  const publicChannel = channel.data;
  const path = channelPath(publicChannel.id);

  return (
    <div className={styles.page}>
      <ChannelHeader channel={publicChannel} owner={owner.data} viewerId={viewerId} />
      <nav aria-label="Разделы канала" className={styles.tabs}>
        {tabs.map(({ id, label, path: suffix }) => (
          <Link aria-current={tab === id ? "page" : undefined} href={path + suffix} key={id}>{label}</Link>
        ))}
      </nav>
      <div className={styles.content} key={tab}>
        {tab === "home" && (
          <>
            {publicChannel.videosCount === 0 && <p className={styles.state}>На канале пока нет публикаций.</p>}
            {publicChannel.videosCount > 0 && (
              <>
                <ChannelVideos channelId={publicChannel.id} viewerId={viewerId} contentType="Video" preview />
                <ChannelVideos channelId={publicChannel.id} viewerId={viewerId} contentType="Short" preview />
              </>
            )}
          </>
        )}
        {tab === "videos" && <ChannelVideos channelId={publicChannel.id} viewerId={viewerId} contentType="Video" />}
        {tab === "shorts" && <ChannelVideos channelId={publicChannel.id} viewerId={viewerId} contentType="Short" />}
        {tab === "about" && <ChannelAbout channel={publicChannel} owner={owner.data} />}
      </div>
    </div>
  );
}
