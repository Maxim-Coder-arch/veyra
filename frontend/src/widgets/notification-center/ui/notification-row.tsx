"use client";

import { useQuery } from "@tanstack/react-query";
import { AtSign, Check, ChevronRight, Film, LockKeyhole, Mail, MessageSquare, Trash2, UserPlus } from "lucide-react";
import { useEffect, useRef, useState } from "react";

import { useChannelImage } from "@/entities/channel";
import type { NotificationItem, NotificationKind } from "@/entities/notification";
import { publicUserOptions } from "@/entities/user";
import { watchVideoOptions } from "@/entities/video";

import type { NotificationAction } from "../model/use-notification-actions";
import { notificationTarget } from "../model/notification-target";
import styles from "./notification-center.module.scss";

const eventDetails = {
  NewVideo: { title: "Новое видео в подписках", icon: Film, subject: "" },
  CommentReply: { title: "Ответ на ваш комментарий", icon: MessageSquare, subject: "" },
  Mention: { title: "Вас упомянули в комментарии", icon: AtSign, subject: "" },
  NewSubscriber: { title: "Новый подписчик", icon: UserPlus, subject: "" },
  PasswordChanged: { title: "Пароль изменён", icon: LockKeyhole, subject: "Безопасность аккаунта" },
  EmailChanged: { title: "Адрес почты изменён", icon: Mail, subject: "Безопасность аккаунта" },
} satisfies Record<NotificationKind, { title: string; icon: typeof Film; subject: string }>;

const eventTime = new Intl.DateTimeFormat("ru", { dateStyle: "medium", timeStyle: "short" });

interface NotificationRowProps {
  item: NotificationItem;
  viewerId: string;
  busy: boolean;
  run: (action: NotificationAction) => void;
}

export function NotificationRow({ item, viewerId, busy, run }: NotificationRowProps) {
  const isPublication = item.kind === "NewVideo";
  const identityId = isPublication ? item.videoId : item.actorId;
  const row = useRef<HTMLLIElement>(null);
  const [visible, setVisible] = useState(false);

  useEffect(() => {
    if (!identityId || !row.current) return;
    if (typeof IntersectionObserver === "undefined") {
      setVisible(true);
      return;
    }

    const observer = new IntersectionObserver(([entry]) => {
      if (entry?.isIntersecting) {
        setVisible(true);
        observer.disconnect();
      }
    });
    observer.observe(row.current);
    return () => observer.disconnect();
  }, [identityId]);

  const { data: actor } = useQuery({
    ...publicUserOptions(item.actorId ?? "", viewerId),
    enabled: visible && !isPublication && Boolean(item.actorId),
  });
  const { data: publication } = useQuery({
    ...watchVideoOptions(item.videoId ?? "", viewerId),
    enabled: visible && isPublication && Boolean(item.videoId),
  });
  const channelAvatar = useChannelImage(isPublication ? publication?.channel.channelAvatarUrl ?? null : null, viewerId);
  const avatar = isPublication ? channelAvatar : actor?.avatarUrl;
  const { title, subject, icon: Icon } = eventDetails[item.kind] ??
    { title: "Уведомление", subject: "", icon: Mail };
  const unread = !item.readAt;
  const time = new Date(item.createdAt);
  const actorLabel = isPublication ? publication?.channel.channelName : actor?.displayName || actor?.username || subject;
  const target = notificationTarget(item);
  const openLabel = target?.kind === "video"
    ? target.discussion ? "Открыть обсуждение" : "Открыть видео"
    : target?.kind === "channel" ? "Открыть ваш канал" : "Открыть настройки аккаунта";

  const summary = <>
    <span className={styles.marker} data-kind={item.kind}>
      <Icon aria-hidden="true" />
      {avatar && (
        <img alt="" key={avatar} loading="lazy" onError={(event) => { event.currentTarget.hidden = true; }}
          referrerPolicy="no-referrer" src={avatar} />
      )}
    </span>
    <span className={styles.summary}>
      <span className={styles.eventTitle}>
        {unread && <span aria-label="Непрочитанное" className={styles.dot} role="img" />}
        {title}
      </span>
      {actorLabel && <span className={styles.actor}>{actorLabel}</span>}
      <time className={styles.date} dateTime={item.createdAt}>{eventTime.format(time)}</time>
    </span>
  </>;

  return (
    <li className={styles.row} data-unread={unread || undefined} ref={row}>
      {target ? (
        <button aria-disabled={busy} className={styles.destination} onClick={() => run({ kind: "open", item })}
          title={openLabel} type="button">
          {summary}
          <ChevronRight aria-hidden="true" className={styles.arrow} />
        </button>
      ) : <div className={styles.destination}>{summary}</div>}
      <div className={styles.rowActions}>
        {unread && (
          <button aria-disabled={busy} aria-label="Отметить прочитанным" className={styles.iconButton}
            onClick={() => run({ kind: "read", id: item.id })} title="Отметить прочитанным" type="button">
            <Check aria-hidden="true" />
          </button>
        )}
        <button aria-disabled={busy} aria-label="Удалить уведомление" className={styles.iconButton}
          onClick={() => run({ kind: "delete", id: item.id })} title="Удалить" type="button">
          <Trash2 aria-hidden="true" />
        </button>
      </div>
    </li>
  );
}
