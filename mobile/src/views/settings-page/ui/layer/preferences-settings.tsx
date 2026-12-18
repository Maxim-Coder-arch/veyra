import { useQuery } from "@tanstack/react-query";

import { ScrollView, Text, View } from "react-native";

import { preferencesResource, videoQualities, type UserPreferences, } from "@/entities/user-settings";

import { feedThemes, type FeedTheme } from "@/shared/model/appearance";

import { useCurrentUser } from "@/shared/model/auth";

import { SelectMenu } from "@/shared/ui/select-menu";

import { WorkspaceError, WorkspaceLoading, workspace, } from "@/shared/ui/workspace";

import { SaveSettings, SettingToggle, useSettingsDraft, } from "./setting-controls";

import { styles } from "../styles/settings-page.styles";

const themeOptions = (Object.keys(feedThemes) as FeedTheme[]).map((theme) => ({
  value: theme,
  label: feedThemes[theme],
}));

const qualityOptions = videoQualities.map((quality) => ({
  value: quality,
  label: quality === "auto" ? "Авто" : quality,
}));

const playbackToggles = [
  {
    key: "autoplayNextVideo",
    label: "Автовоспроизведение следующего видео",
  },
  { key: "autoplayPreviews", label: "Предпросмотр видео" },
  { key: "previewSoundEnabled", label: "Звук предпросмотра" },
  { key: "defaultSubtitlesEnabled", label: "Субтитры по умолчанию" },
] as const;

function PreferencesForm({
  initial,
  userId,
}: {
  initial: UserPreferences;
  userId: string;
}) {
  const form = useSettingsDraft(initial, preferencesResource, userId);

  return (
    <View style={workspace.panel}>
      <View style={styles.group}>
        <Text style={styles.groupTitle}>Интерфейс</Text>
        <View style={styles.rows}>
          <View style={styles.selectRow}>
            <Text style={styles.rowLabel}>Тема</Text>
            <SelectMenu
              disabled={form.busy}
              label="Тема оформления"
              onChange={(theme) => form.setValue("theme", theme)}
              options={themeOptions}
              value={form.values.theme}
            />
          </View>
          <View style={styles.settingRow}>
            <View style={styles.rowText}>
              <Text style={styles.rowLabel}>Язык</Text>
              <Text style={styles.rowDetail}>
                Пока доступен только русский.
              </Text>
            </View>
            <Text style={styles.rowLabel}>Русский</Text>
          </View>
          <SettingToggle
            checked={form.values.reduceMotion}
            disabled={form.busy}
            label="Уменьшить анимации"
            onChange={(value) => form.setValue("reduceMotion", value)}
          />
        </View>
      </View>

      <View style={styles.group}>
        <Text style={styles.groupTitle}>Воспроизведение</Text>
        <Text style={styles.note}>
          Предпочтения сохраняются в аккаунте. Текущий плеер и карточки ещё не
          применяют эти параметры.
        </Text>
        <View style={styles.rows}>
          {playbackToggles.map(({ key, label }) => (
            <SettingToggle
              checked={form.values[key]}
              disabled={form.busy}
              key={key}
              label={label}
              onChange={(value) => form.setValue(key, value)}
            />
          ))}
          <View style={styles.selectRow}>
            <Text style={styles.rowLabel}>Качество по умолчанию</Text>
            <SelectMenu
              disabled={form.busy}
              label="Качество видео"
              onChange={(quality) =>
                form.setValue("defaultVideoQuality", quality)
              }
              options={qualityOptions}
              value={form.values.defaultVideoQuality}
            />
          </View>
        </View>
      </View>

      <SaveSettings {...form} />
    </View>
  );
}

export function PreferencesSection() {
  const userId = useCurrentUser().data?.id ?? "";
  const query = useQuery(preferencesResource.options(userId));

  if (query.isPending) {
    return (
      <View style={styles.sectionContent}>
        <WorkspaceLoading label="Загрузка предпочтений" />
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
      <PreferencesForm initial={query.data} userId={userId} />
    </ScrollView>
  );
}
