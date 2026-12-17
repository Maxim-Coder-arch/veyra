"use client";

import { useQuery } from "@tanstack/react-query";

import {
  notificationsResource,
  privacyResource,
  type NotificationSettings,
  type PrivacySettings,
} from "@/entities/user-settings";
import { useCurrentUser } from "@/shared/model/auth";
import { WorkspaceError, WorkspaceLoading } from "@/shared/ui/workspace";

import { SaveSettings, SettingToggle, useSettingsDraft } from "./setting-controls";
import styles from "./settings.module.scss";

type Group<T> = {
  title: string;
  fields: readonly { key: keyof T; label: string; detail?: string }[];
};

const privacyGroups: Group<PrivacySettings>[] = [{
  title: "Видимость",
  fields: [
    { key: "isProfilePublic", label: "Публичный профиль", detail: "Разрешить другим пользователям открывать ваш профиль." },
    { key: "isDiscoverable", label: "Можно найти профиль", detail: "Профиль может появляться в списках только при включённой публичности." },
    { key: "isSubscriptionsPublic", label: "Публичные подписки", detail: "Сохраняется для будущего раздела подписок." },
    { key: "isLikedVideosPublic", label: "Публичные понравившиеся видео", detail: "Сохраняется для будущего списка понравившихся видео." },
    { key: "isWatchHistoryPublic", label: "Публичная история просмотров", detail: "Сохраняется для будущего раздела истории." },
  ],
}];

const notificationGroups: Group<NotificationSettings>[] = [{
  title: "События",
  fields: [
    { key: "newVideosFromSubscriptions", label: "Новые видео из подписок" },
    { key: "commentReplies", label: "Ответы на комментарии" },
    { key: "mentions", label: "Упоминания" },
    { key: "newSubscribers", label: "Новые подписчики" },
    { key: "liveStreamStarted", label: "Начало прямого эфира" },
    { key: "systemNotifications", label: "Системные уведомления" },
  ],
}, {
  title: "Доставка",
  fields: [
    { key: "inAppNotifications", label: "В приложении" },
    { key: "emailNotifications", label: "По электронной почте" },
  ],
}];

function PolicyForm<T extends Record<keyof T, boolean>>({ value, resource, userId, groups, note }: {
  value: T;
  resource: Parameters<typeof useSettingsDraft<T>>[1];
  userId: string;
  groups: Group<T>[];
  note?: string;
}) {
  const form = useSettingsDraft(value, resource, userId);

  return (
    <form aria-busy={form.busy} className={styles.panel} onSubmit={(event) => { event.preventDefault(); form.save(); }}>
      {note && <p className={styles.note}>{note}</p>}
      {groups.map(({ title, fields }) => (
        <section key={title}>
          <h3>{title}</h3>
          <div className={styles.rows}>
            {fields.map(({ key, label, detail }) => (
              <SettingToggle
                checked={form.values[key]}
                detail={detail}
                disabled={form.busy}
                key={String(key)}
                label={label}
                onChange={(checked) => form.setValue(key, checked as T[typeof key])}
              />
            ))}
          </div>
        </section>
      ))}
      <SaveSettings {...form} />
    </form>
  );
}

export function PrivacySection() {
  const userId = useCurrentUser().data?.id ?? "";
  const query = useQuery(privacyResource.options(userId));
  if (query.isPending) return <WorkspaceLoading label="Загрузка настроек приватности" />;
  if (query.isError) return <WorkspaceError error={query.error} onRetry={() => void query.refetch()} />;
  return <PolicyForm groups={privacyGroups} resource={privacyResource} userId={userId} value={query.data} />;
}

export function NotificationsSection() {
  const userId = useCurrentUser().data?.id ?? "";
  const query = useQuery(notificationsResource.options(userId));
  if (query.isPending) return <WorkspaceLoading label="Загрузка настроек уведомлений" />;
  if (query.isError) return <WorkspaceError error={query.error} onRetry={() => void query.refetch()} />;
  return (
    <PolicyForm
      groups={notificationGroups}
      note="Выбор сохраняется в аккаунте. Автоматическая доставка уведомлений для этих событий пока не подключена."
      resource={notificationsResource}
      userId={userId}
      value={query.data}
    />
  );
}
