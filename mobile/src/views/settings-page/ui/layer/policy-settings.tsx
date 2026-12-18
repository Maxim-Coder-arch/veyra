import { useQuery } from "@tanstack/react-query";

import { ScrollView, Text, View } from "react-native";

import { notificationsResource, privacyResource, type NotificationSettings, type PrivacySettings, } from "@/entities/user-settings";

import { useCurrentUser } from "@/shared/model/auth";

import { WorkspaceError, WorkspaceLoading, workspace, } from "@/shared/ui/workspace";

import { SaveSettings, SettingToggle, useSettingsDraft, } from "./setting-controls";

import { styles } from "../styles/settings-page.styles";

type Group<T> = {
  title: string;
  fields: readonly { key: keyof T; label: string; detail?: string }[];
};

const privacyGroups: Group<PrivacySettings>[] = [
  {
    title: "Видимость",
    fields: [
      {
        key: "isProfilePublic",
        label: "Публичный профиль",
        detail: "Разрешить другим пользователям открывать ваш профиль.",
      },
      {
        key: "isDiscoverable",
        label: "Можно найти профиль",
        detail:
          "Профиль может появляться в списках только при включённой публичности.",
      },
      {
        key: "isSubscriptionsPublic",
        label: "Публичные подписки",
        detail: "Сохраняется для будущего раздела подписок.",
      },
      {
        key: "isLikedVideosPublic",
        label: "Публичные понравившиеся видео",
        detail: "Сохраняется для будущего списка понравившихся видео.",
      },
      {
        key: "isWatchHistoryPublic",
        label: "Публичная история просмотров",
        detail: "Сохраняется для будущего раздела истории.",
      },
    ],
  },
];

const notificationGroups: Group<NotificationSettings>[] = [
  {
    title: "События",
    fields: [
      {
        key: "newVideosFromSubscriptions",
        label: "Новые видео из подписок",
      },
      { key: "commentReplies", label: "Ответы на комментарии" },
      { key: "mentions", label: "Упоминания" },
      { key: "newSubscribers", label: "Новые подписчики" },
      { key: "liveStreamStarted", label: "Начало прямого эфира" },
      { key: "systemNotifications", label: "Системные уведомления" },
    ],
  },
  {
    title: "Доставка",
    fields: [
      { key: "inAppNotifications", label: "В приложении" },
      { key: "emailNotifications", label: "По электронной почте" },
    ],
  },
];

function PolicyForm<T extends Record<keyof T, boolean>>({
  value,
  resource,
  userId,
  groups,
  note,
}: {
  value: T;
  resource: Parameters<typeof useSettingsDraft<T>>[1];
  userId: string;
  groups: Group<T>[];
  note?: string;
}) {
  const form = useSettingsDraft(value, resource, userId);

  return (
    <View style={workspace.panel}>
      {note && <Text style={styles.note}>{note}</Text>}

      {groups.map(({ title, fields }) => (
        <View key={title} style={styles.group}>
          <Text style={styles.groupTitle}>{title}</Text>
          <View style={styles.rows}>
            {fields.map(({ key, label, detail }) => (
              <SettingToggle
                checked={Boolean(form.values[key])}
                detail={detail}
                disabled={form.busy}
                key={String(key)}
                label={label}
                onChange={(checked) =>
                  form.setValue(key, checked as T[typeof key])
                }
              />
            ))}
          </View>
        </View>
      ))}

      <SaveSettings {...form} />
    </View>
  );
}

export function PrivacySection() {
  const userId = useCurrentUser().data?.id ?? "";
  const query = useQuery(privacyResource.options(userId));

  if (query.isPending) {
    return (
      <View style={styles.sectionContent}>
        <WorkspaceLoading label="Загрузка настроек приватности" />
      </View>
    );
  }

  if (query.isError) {
    return (
      <View style={styles.sectionContent}>
        <WorkspaceError
          error={query.error}
          onRetry={() => void query.refetch()}
        />
      </View>
    );
  }

  return (
    <ScrollView
      contentContainerStyle={styles.sectionContent}
      keyboardShouldPersistTaps="handled"
      showsVerticalScrollIndicator={false}
      style={styles.scroll}
    >
      <PolicyForm
        groups={privacyGroups}
        resource={privacyResource}
        userId={userId}
        value={query.data}
      />
    </ScrollView>
  );
}

export function NotificationsSection() {
  const userId = useCurrentUser().data?.id ?? "";
  const query = useQuery(notificationsResource.options(userId));

  if (query.isPending) {
    return (
      <View style={styles.sectionContent}>
        <WorkspaceLoading label="Загрузка настроек уведомлений" />
      </View>
    );
  }

  if (query.isError) {
    return (
      <View style={styles.sectionContent}>
        <WorkspaceError
          error={query.error}
          onRetry={() => void query.refetch()}
        />
      </View>
    );
  }

  return (
    <ScrollView
      contentContainerStyle={styles.sectionContent}
      keyboardShouldPersistTaps="handled"
      showsVerticalScrollIndicator={false}
      style={styles.scroll}
    >
      <PolicyForm
        groups={notificationGroups}
        note="Выбор сохраняется в аккаунте. Автоматическая доставка уведомлений для этих событий пока не подключена."
        resource={notificationsResource}
        userId={userId}
        value={query.data}
      />
    </ScrollView>
  );
}
