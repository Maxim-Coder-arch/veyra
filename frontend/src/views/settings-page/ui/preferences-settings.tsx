"use client";

import { useQuery } from "@tanstack/react-query";

import { preferencesResource, videoQualities, type UserPreferences } from "@/entities/user-settings";
import { useSettingsDraft } from "@/features/user-settings/use-settings-draft";
import { feedThemes, type FeedTheme } from "@/shared/model/appearance";
import { useCurrentUser } from "@/shared/model/auth";
import { SelectMenu } from "@/shared/ui/select-menu";
import { WorkspaceError, WorkspaceLoading } from "@/shared/ui/workspace";

import { SaveSettings, SettingToggle } from "./setting-controls";
import styles from "./settings.module.scss";

const themeOptions = (Object.keys(feedThemes) as FeedTheme[]).map((theme) => ({ value: theme, label: feedThemes[theme] }));
const qualityOptions = videoQualities.map((quality) => ({ value: quality, label: quality === "auto" ? "Авто" : quality }));

const playbackToggles = [
  { key: "autoplayNextVideo", label: "Следующее видео автоматически", detail: "При завершении видео открывается первая доступная рекомендация." },
  { key: "autoplayPreviews", label: "Предпросмотр видео", detail: "Короткое воспроизведение при наведении мыши. При уменьшении движения предпросмотр отключается." },
  { key: "previewSoundEnabled", label: "Звук предпросмотра", detail: "Звук включается, когда это разрешено браузером и другой ролик не играет со звуком." },
  { key: "defaultSubtitlesEnabled", label: "Субтитры по умолчанию", detail: "Показывать автоматически в видео, где есть дорожки субтитров." },
] as const;

function PreferencesForm({ initial, userId }: { initial: UserPreferences; userId: string }) {
  const form = useSettingsDraft(initial, preferencesResource, userId);

  return (
    <form aria-busy={form.busy} className={styles.policyForm} onSubmit={(event) => { event.preventDefault(); form.save(); }}>
      <section className={styles.panel}>
        <h3>Интерфейс</h3>
        <div className={styles.rows}>
          <div className={styles.selectRow}>
            <span><strong>Тема</strong><small>Действует на всех страницах Veyra.</small></span>
            <SelectMenu disabled={form.busy} label="Тема оформления" onChange={(theme) => form.setValue("theme", theme)} options={themeOptions} placement="below" value={form.values.theme} />
          </div>
          <div className={styles.settingRow}>
            <span><strong>Язык интерфейса</strong><small>Доступный язык платформы.</small></span>
            <span lang="ru">{form.values.language === "ru" ? "Русский" : form.values.language}</span>
          </div>
          <SettingToggle checked={form.values.reduceMotion} disabled={form.busy} label="Уменьшить анимации" detail="Уменьшает движение в интерфейсе, сохраняя системный выбор." onChange={(value) => form.setValue("reduceMotion", value)} />
        </div>
      </section>

      <section className={styles.panel}>
        <h3>Воспроизведение</h3>
        <div className={styles.rows}>
          {playbackToggles.map(({ key, label, detail }) => (
            <SettingToggle checked={form.values[key]} detail={detail} disabled={form.busy || (key === "previewSoundEnabled" && !form.values.autoplayPreviews)} key={key} label={label} onChange={(value) => form.setValue(key, value)} />
          ))}
          <div className={styles.selectRow}>
            <span><strong>Качество по умолчанию</strong><small>Плеер выберет доступное разрешение до указанного значения.</small></span>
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
  if (!query.data) return <WorkspaceError error={query.error} onRetry={() => void query.refetch()} />;
  return <PreferencesForm initial={query.data} key={userId} userId={userId} />;
}
