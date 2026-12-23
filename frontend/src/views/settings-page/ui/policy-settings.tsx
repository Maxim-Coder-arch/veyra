"use client";

import { useQuery } from "@tanstack/react-query";

import {
  notificationsResource,
  privacyResource,
  type NotificationSettings,
  type PrivacySettings,
} from "@/entities/user-settings";
import { useSettingsDraft } from "@/features/user-settings/use-settings-draft";
import { useCurrentUser } from "@/shared/model/auth";
import { WorkspaceError, WorkspaceLoading } from "@/shared/ui/workspace";

import { SaveSettings, SettingToggle } from "./setting-controls";
import styles from "./settings.module.scss";

type Group<T> = {
  title: string;
  fields: readonly { key: keyof T; label: string; detail: string; unavailable?: boolean }[];
};

const privacyGroups: Group<PrivacySettings>[] = [{
  title: "Видимость профиля",
  fields: [
    { key: "isProfilePublic", label: "Публичный профиль", detail: "Другие пользователи могут открыть ваш профиль и публичный канал. При скрытом профиле списки активности тоже недоступны другим." },
    { key: "isDiscoverable", label: "Показывать в подборках", detail: "Публичный профиль, канал и публикации могут появляться в списках, рекомендациях и трендах. При выключенной настройке прямые ссылки на публичные страницы работают." },
  ],
}, {
  title: "Активность",
  fields: [
    { key: "isSubscriptionsPublic", label: "Подписки", detail: "Разрешить другим просматривать список каналов, на которые вы подписаны." },
    { key: "isLikedVideosPublic", label: "Понравившиеся видео", detail: "Показывать список понравившихся видео и разрешить отображать ваш профиль среди отметивших видео." },
    { key: "isWatchHistoryPublic", label: "История просмотров", detail: "Разрешить просмотр вашей истории в пределах доступных другим видео." },
  ],
}];

const notificationGroups: Group<NotificationSettings>[] = [{
  title: "Каналы доставки",
  fields: [
    { key: "inAppNotifications", label: "В приложении", detail: "Новые уведомления появятся под колокольчиком в шапке Veyra." },
    { key: "emailNotifications", label: "По электронной почте", detail: "Требуется подтверждённый адрес и настроенная отправка писем на сервере." },
  ],
}, {
  title: "События",
  fields: [
    { key: "newVideosFromSubscriptions", label: "Новые видео из подписок", detail: "Когда автор, на которого вы подписаны, публикует новое видео." },
    { key: "commentReplies", label: "Ответы на комментарии", detail: "Когда кто-то отвечает на ваш комментарий." },
    { key: "mentions", label: "Упоминания", detail: "Когда в комментарии указывают ваше @имя." },
    { key: "newSubscribers", label: "Новые подписчики", detail: "Когда пользователь подписывается на ваш канал." },
    { key: "systemNotifications", label: "Уведомления об аккаунте", detail: "Например, об изменении пароля или адреса почты." },
    { key: "liveStreamStarted", label: "Начало прямого эфира", detail: "Уведомления о прямых эфирах пока недоступны.", unavailable: true },
  ],
}];

function PolicyForm<T extends Record<keyof T, boolean>>({ value, resource, userId, groups }: {
  value: T;
  resource: Parameters<typeof useSettingsDraft<T>>[1];
  userId: string;
  groups: Group<T>[];
}) {
  const form = useSettingsDraft(value, resource, userId);

  return (
    <form aria-busy={form.busy} className={styles.policyForm} onSubmit={(event) => { event.preventDefault(); form.save(); }}>
      {groups.map(({ title, fields }) => (
        <section className={styles.panel} key={title}>
          <h3>{title}</h3>
          <div className={styles.rows}>
            {fields.map(({ key, label, detail, unavailable }) => (
              <SettingToggle
                checked={!unavailable && form.values[key]}
                detail={detail}
                disabled={form.busy || Boolean(unavailable)}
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
  if (!query.data) return <WorkspaceError error={query.error} onRetry={() => void query.refetch()} />;
  return <PolicyForm groups={privacyGroups} key={userId} resource={privacyResource} userId={userId} value={query.data} />;
}

export function NotificationsSection() {
  const userId = useCurrentUser().data?.id ?? "";
  const query = useQuery(notificationsResource.options(userId));
  if (query.isPending) return <WorkspaceLoading label="Загрузка настроек уведомлений" />;
  if (!query.data) return <WorkspaceError error={query.error} onRetry={() => void query.refetch()} />;
  return <PolicyForm groups={notificationGroups} key={userId} resource={notificationsResource} userId={userId} value={query.data} />;
}
