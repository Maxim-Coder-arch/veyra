"use client";

import { useInfiniteQuery, useQuery } from "@tanstack/react-query";
import { ArrowLeft, LibraryBig } from "lucide-react";
import Link from "next/link";
import { useEffect } from "react";

import { channelOptions, useChannelImage } from "@/entities/channel";
import { librarySectionOptions } from "@/entities/user-library";
import { studioPublicationsOptions } from "@/entities/video/studio";
import { useCurrentUser } from "@/shared/model/auth";

import { librarySections, librarySectionTitle, type LibrarySectionId } from "../sections";
import { LibraryPublication, LibrarySubscription, LibraryVideo } from "./library-cards";
import { LibrarySection, LibrarySkeleton } from "./library-section";
import styles from "./user-library.module.scss";

const PREVIEW_SIZE = 6;
const countFormat = new Intl.NumberFormat("ru");

function uniqueItems<T>(pages: { items: T[] }[] | undefined, id: (item: T) => string) {
  const seen = new Set<string>();
  return pages?.flatMap(({ items }) => items).filter((item) => {
    const key = id(item);
    if (seen.has(key)) return false;
    seen.add(key);
    return true;
  }) ?? [];
}

export function UserLibrary({ section }: { section?: LibrarySectionId }) {
  const viewer = useCurrentUser();
  const user = viewer.data;

  return (
    <div className={styles.library}>
      <header className={styles.header}>
        {section && <Link className={styles.control} href="/for-you"><ArrowLeft aria-hidden="true" /> Ваша библиотека</Link>}
        <h1>{section ? librarySectionTitle(section) : "Ваша библиотека"}</h1>
      </header>
      {viewer.isPending ? <LibrarySkeleton /> : user ? (
        <LibraryContent key={user.id} section={section} viewerId={user.id} />
      ) : (
        <div className={styles.feedback}>
          <LibraryBig aria-hidden="true" />
          <p>Войдите, чтобы открыть свою библиотеку.</p>
          <Link className={styles.control} href="/auth/login">Войти</Link>
        </div>
      )}
    </div>
  );
}

function LibraryContent({ section, viewerId }: {
  section?: LibrarySectionId;
  viewerId: string;
}) {
  const active = (id: LibrarySectionId) => !section || section === id;
  const history = useInfiniteQuery({ ...librarySectionOptions("history", viewerId), enabled: active("history") });
  const liked = useInfiniteQuery({ ...librarySectionOptions("liked", viewerId), enabled: active("liked") });
  const subscriptions = useInfiniteQuery({ ...librarySectionOptions("subscriptions", viewerId), enabled: active("subscriptions") });
  const commented = useInfiniteQuery({ ...librarySectionOptions("commented", viewerId), enabled: active("commented") });
  const { data: ownChannel } = useQuery({ ...channelOptions(viewerId), enabled: active("uploads") });
  const ownChannelAvatar = useChannelImage(active("uploads") ? ownChannel?.avatarUrl ?? null : null, viewerId);
  const channel = ownChannel && { ...ownChannel, avatarUrl: ownChannelAvatar };
  const uploads = useInfiniteQuery({ ...studioPublicationsOptions(viewerId), enabled: active("uploads") });
  const published = uniqueItems(uploads.data?.pages, (item) => item.id).filter((item) => item.isReadyForPlayback);
  const { fetchNextPage, hasNextPage, isFetching, isError } = uploads;
  const needsPublishedPage = active("uploads") && published.length === 0 && hasNextPage;

  useEffect(() => {
    if (needsPublishedPage && !isFetching && !isError) void fetchNextPage({ cancelRefetch: false });
  }, [fetchNextPage, isError, isFetching, needsPublishedPage]);

  const previewEnd = section ? undefined : PREVIEW_SIZE;
  const strips = {
    history: {
      state: history,
      cards: uniqueItems(history.data?.pages, ({ video }) => video.videoId).slice(0, previewEnd)
        .map(({ video, lastViewedAt, progressPercent, watchedSeconds, isCompleted }) =>
          <LibraryVideo activity={{ at: lastViewedAt }} key={video.videoId}
            progress={{ percent: progressPercent, seconds: watchedSeconds, completed: isCompleted }}
            short={video.contentType === "Short"} video={video} viewerId={viewerId} />),
    },
    liked: {
      state: liked,
      cards: uniqueItems(liked.data?.pages, ({ video }) => video.videoId).slice(0, previewEnd)
        .map(({ video, likedAt }) => <LibraryVideo activity={{ at: likedAt }} key={video.videoId}
          short={video.contentType === "Short"} video={video} viewerId={viewerId} />),
    },
    subscriptions: {
      state: subscriptions,
      cards: uniqueItems(subscriptions.data?.pages, (channel) => channel.channelId).slice(0, previewEnd)
        .map((channel) => <LibrarySubscription channel={channel} key={channel.channelId} />),
    },
    commented: {
      state: commented,
      cards: uniqueItems(commented.data?.pages, ({ video }) => video.videoId).slice(0, previewEnd)
        .map(({ video, lastCommentedAt, userCommentsCount }) => <LibraryVideo
          activity={{ at: lastCommentedAt, label: `Ваши комментарии · ${countFormat.format(userCommentsCount)}` }}
          key={video.videoId} short={video.contentType === "Short"} video={video} viewerId={viewerId} />),
    },
    uploads: {
      state: { ...uploads, isPending: uploads.isPending || (needsPublishedPage && !uploads.isError) },
      cards: published.slice(0, previewEnd)
        .map((video) => <LibraryPublication channel={channel} key={video.id} video={video} viewerId={viewerId} />),
    },
  };
  const visible = section ? [section] : librarySections;
  const empty = !section && visible.every((id) => !strips[id].cards.length && !strips[id].state.isPending && !strips[id].state.isError);

  if (empty) {
    return <p className={styles.empty}>Здесь появятся просмотренные и понравившиеся видео, подписки, обсуждения и ваши публикации.</p>;
  }

  return visible.map((id) => (
    <LibrarySection count={strips[id].cards.length} full={Boolean(section)} id={id} key={id} state={strips[id].state}>
      {strips[id].cards}
    </LibrarySection>
  ));
}
