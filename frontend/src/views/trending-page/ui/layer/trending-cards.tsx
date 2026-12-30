import { ArrowUpRight, UserRound } from "lucide-react";


import { TrendVideoPreview, TrendImage } from "@/widgets/category-card";
import { ChannelLink } from "@/shared/ui/channel-link";

import type { TrendingChannel } from "../../model/overview";
import styles from "../styles/trending-page.module.scss";

const count = new Intl.NumberFormat("ru");
const delta = new Intl.NumberFormat("ru", { signDisplay: "exceptZero" });

export function TrendingAuthorCard({ channel, netSubscribers }: {
  channel: TrendingChannel;
  netSubscribers: number | null;
}) {
  return (
    <article className={styles.authorCard}>
      <ChannelLink channelId={channel.id} className={styles.authorProfile} label={channel.name}>
        <div className={styles.authorBanner} aria-hidden="true"><TrendImage src={channel.bannerUrl} /></div>
        <div className={styles.authorIdentity}>
          <div className={styles.authorAvatar} aria-hidden="true">
            <UserRound /><TrendImage src={channel.avatarUrl} />
          </div>
          <div className={styles.authorCopy}>
            <h3>{channel.name}</h3>
            {channel.slug && <span className={styles.muted}>@{channel.slug}</span>}
          </div>
          <ArrowUpRight aria-hidden="true" />
        </div>
      </ChannelLink>
      <div className={styles.authorStats}>
        <span className={styles.authorCount}>{count.format(channel.subscribersCount)}</span>
        <span className={styles.muted}>Подписчики</span>
        {netSubscribers !== null && <span className={styles.change} data-positive={netSubscribers > 0}>
          {delta.format(netSubscribers)} за период
        </span>}
      </div>
      <div className={styles.authorLatest}>
        {channel.latestVideo
          ? <><span className={styles.muted}>Последняя публикация</span>
            <TrendVideoPreview compact video={channel.latestVideo} /></>
          : <span className={styles.muted}>Публичных публикаций нет</span>}
      </div>
    </article>
  );
}

export function TrendingViewChange({ views, previousViews }: { views: number; previousViews: number }) {
  return (
    <p className={styles.videoChange}>
      <strong className={styles.change} data-positive={views > previousViews}>
        {delta.format(views - previousViews)}
      </strong>
      {" "}квалиф. просмотров к прошлому периоду
    </p>
  );
}
