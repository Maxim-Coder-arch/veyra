"use client";

import { useQuery } from "@tanstack/react-query";

import { preferencesResource, videoQualities, type UserPreferences } from "@/entities/user-settings";
import { feedThemes, type FeedTheme } from "@/shared/model/appearance";
import { useCurrentUser } from "@/shared/model/auth";
import { SelectMenu } from "@/shared/ui/select-menu";
import { WorkspaceError, WorkspaceLoading } from "@/shared/ui/workspace";

import { SaveSettings, SettingToggle, useSettingsDraft } from "./setting-controls";
import styles from "./settings.module.scss";

const themeOptions = (Object.keys(feedThemes) as FeedTheme[]).map((theme) => ({ value: theme, label: feedThemes[theme] }));
const qualityOptions = videoQualities.map((quality) => ({ value: quality, label: quality === "auto" ? "Авто" : quality }));

const playbackToggles = [
  { key: "autoplayNextVideo", label: "Автовоспроизведение следующего видео" },
  { key: "autoplayPreviews", label: "Предпросмотр видео" },
  { key: "previewSoundEnabled", label: "Звук предпросмотра" },
  { key: "defaultSubtitlesEnabled", label: "Субтитры по умолчанию" },
] as const;

function PreferencesForm({ initial, userId }: { initial: UserPreferences; userId: string }) {
  const form = useSettingsDraft(initial, preferencesResource, userId);

  return (
    <form aria-busy={form.busy} className={styles.panel} onSubmit={(event) => { event.preventDefault(); form.save(); }}>
      <section>
        <h3>Интерфейс</h3>
        <div className={styles.rows}>
          <div className={styles.selectRow}>
            <strong>Тема</strong>
            <SelectMenu disabled={form.busy} label="Тема оформления" onChange={(theme) => form.setValue("theme", theme)} options={themeOptions} placement="below" value={form.values.theme} />
          </div>
          <div className={styles.settingRow}>
            <span><strong>Язык</strong><small>Пока доступен только русский.</small></span>
            <span>Русский</span>
          </div>
          <SettingToggle checked={form.values.reduceMotion} disabled={form.busy} label="Уменьшить анимации" onChange={(value) => form.setValue("reduceMotion", value)} />
        </div>
      </section>

      <section>
        <h3>Воспроизведение</h3>
        <p className={styles.note}>Предпочтения сохраняются в аккаунте. Текущий плеер и карточки ещё не применяют эти параметры.</p>
        <div className={styles.rows}>
          {playbackToggles.map(({ key, label }) => (
            <SettingToggle checked={form.values[key]} disabled={form.busy} key={key} label={label} onChange={(value) => form.setValue(key, value)} />
          ))}
          <div className={styles.selectRow}>
            <strong>Качество по умолчанию</strong>
            <SelectMenu disabled={form.busy} label="Качество видео" onChange={(quality) => form.setValue("defaultVideoQuality", quality)} options={qualityOptions} placement="below" value={form.values.defaultVideoQuality} />
          </div>
        </div>
      </section>

      <SaveSettings {...form} />
    </form>
  );
}

export function PreferencesSection() {
  const userId = useCurrentUser().data?.id ?? "";
  const query = useQuery(preferencesResource.options(userId));
  if (query.isPending) return <WorkspaceLoading label="Загрузка предпочтений" />;
  if (query.isError) return <WorkspaceError error={query.error} onRetry={() => void query.refetch()} />;
  return <PreferencesForm initial={query.data} userId={userId} />;
}
