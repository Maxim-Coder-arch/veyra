import { Bell, Check, PencilLine } from "lucide-react";
import Link from "next/link";

import { type PublicChannel, useChannelImage } from "@/entities/channel";
import type { PublicUser } from "@/entities/user";
import { useChannelSubscription } from "@/features/channel-subscription";
import { getInitials } from "@/shared/lib/user-initials";

import styles from "./channel-page.module.scss";

const formatCount = new Intl.NumberFormat("ru");
const formatDate = new Intl.DateTimeFormat("ru", { dateStyle: "long", timeZone: "UTC" });

export function ChannelHeader({ channel, viewerId }: {
  channel: PublicChannel;
  viewerId: string | null;
}) {
  const avatar = useChannelImage(channel.avatarUrl, viewerId);
  const banner = useChannelImage(channel.bannerUrl, viewerId);
  const subscription = useChannelSubscription(channel.id, viewerId, channel.isSubscribedByCurrentUser);
  const description = channel.description?.trim();

  return (
    <header>
      {channel.bannerUrl && (
        <div className={styles.banner}>
          {banner && <img alt="" decoding="async" src={banner} />}
        </div>
      )}
      <div className={styles.identity}>
        <div aria-hidden="true" className={styles.avatar}>
          {getInitials(channel.name, channel.slug)}
          {avatar && <img alt="" decoding="async" key={avatar} src={avatar}
            onError={(event) => { event.currentTarget.hidden = true; }} />}
        </div>
        <div className={styles.identityCopy}>
          <h1>{channel.name}</h1>
          <div className={styles.metadata}>
            {channel.slug && <span className={styles.handle}>@{channel.slug}</span>}
            <span>Подписчики: {formatCount.format(channel.subscribersCount)}</span>
            <span>Публикации: {formatCount.format(channel.videosCount)}</span>
          </div>
          {description && <p className={styles.description}>{description}</p>}
          {subscription.isError && <p className={styles.error} role="alert">Не удалось изменить подписку. Повторите попытку.</p>}
        </div>
        <div className={styles.action}>
          {viewerId === channel.userId
            ? <Link className={styles.button} href="/studio/settings"><PencilLine aria-hidden="true" /> Редактировать</Link>
            : viewerId
              ? (
                <button aria-pressed={channel.isSubscribedByCurrentUser}
                  className={channel.isSubscribedByCurrentUser ? styles.button : styles.primaryButton}
                  disabled={subscription.isPending} onClick={subscription.toggle} type="button">
                  {channel.isSubscribedByCurrentUser ? <Check aria-hidden="true" /> : <Bell aria-hidden="true" />}
                  {subscription.isPending ? "Сохраняем…" : channel.isSubscribedByCurrentUser ? "Вы подписаны" : "Подписаться"}
                </button>
              )
              : <Link className={styles.button} href="/auth/login"><Bell aria-hidden="true" /> Войти, чтобы подписаться</Link>}
        </div>
      </div>
    </header>
  );
}

export function ChannelAbout({ channel, owner }: { channel: PublicChannel; owner?: PublicUser }) {
  const description = channel.description?.trim();
  const ownerDescription = owner?.description?.trim();

  return (
    <section aria-labelledby="channel-about" className={styles.about}>
      <h2 id="channel-about">О канале</h2>
      <dl>
        <div><dt>Название</dt><dd>{channel.name}</dd></div>
        {channel.slug && <div><dt>Адрес канала</dt><dd>@{channel.slug}</dd></div>}
        <div><dt>Подписчики</dt><dd>{formatCount.format(channel.subscribersCount)}</dd></div>
        <div><dt>Публикации</dt><dd>{formatCount.format(channel.videosCount)}</dd></div>
        {description && <div><dt>Описание канала</dt><dd>{description}</dd></div>}
      </dl>
      {owner && <section aria-labelledby="channel-owner" className={styles.owner}>
        <h3 id="channel-owner">Владелец канала</h3>
        <dl>
          {owner.displayName && <div><dt>Имя</dt><dd>{owner.displayName}</dd></div>}
          <div><dt>Имя пользователя</dt><dd>@{owner.username}</dd></div>
          <div><dt>На Veyra с</dt><dd><time dateTime={owner.createdAt}>{formatDate.format(new Date(owner.createdAt))}</time></dd></div>
          {ownerDescription && <div><dt>О владельце</dt><dd>{ownerDescription}</dd></div>}
        </dl>
      </section>}
    </section>
  );
}
