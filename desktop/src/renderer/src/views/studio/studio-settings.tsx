import { useQuery } from "@tanstack/react-query";
import { useState } from "react";

import {
  channelOptions,
  useChannelImage,
  type ChannelFields,
  type ChannelImageKind,
  type ChannelInfo,
} from "@/entities/channel";
import { ChannelImageEditor } from "@/features/studio-channel/channel-image-editor";
import { ChannelInfoForm } from "@/features/studio-channel/channel-info-form";
import { useChannelChanges } from "@/features/studio-channel/use-channel-changes";
import { useObjectUrl } from "@/shared/lib/object-url";
import { useCurrentUser } from "@/shared/model/auth";
import { getErrorMessage, WorkspaceError, WorkspaceLoading, workspace } from "@/shared/ui/workspace";
import { StudioChannelCard } from "@/widgets/studio-channel-card";

import styles from "./studio-views.module.scss";

const imageKinds = ["avatar", "banner"] as const;

const channelFields = (channel: ChannelInfo): ChannelFields => ({
  name: channel.name,
  slug: channel.slug,
  description: channel.description,
});

type Feedback = { type: "success" | "error"; text: string; section: "media" | "information" };

const ChannelSettings = ({ channel, userId }: { channel: ChannelInfo; userId: string }) => {
  const [draft, setDraft] = useState(() => channelFields(channel));
  const [files, setFiles] = useState<Record<ChannelImageKind, File | null>>({ avatar: null, banner: null });
  const [feedback, setFeedback] = useState<Feedback | null>(null);
  const changes = useChannelChanges(userId);
  const avatarPreview = useObjectUrl(files.avatar);
  const bannerPreview = useObjectUrl(files.banner);
  const currentAvatar = useChannelImage(channel.avatarUrl);
  const currentBanner = useChannelImage(channel.bannerUrl);
  const preview = {
    ...channel,
    ...draft,
    avatarUrl: avatarPreview ?? currentAvatar,
    bannerUrl: bannerPreview ?? currentBanner,
  };
  const dirty =
    draft.name !== channel.name ||
    draft.slug !== channel.slug ||
    (draft.description ?? "") !== (channel.description ?? "");

  const setFile = (kind: ChannelImageKind, file: File | null) => {
    setFiles((current) => ({ ...current, [kind]: file }));
    if (feedback?.section === "media") setFeedback(null);
  };

  const saveFields = async (fields: ChannelFields) => {
    setFeedback(null);
    try {
      const updated = await changes.mutateAsync({ action: "update", fields });
      setDraft(channelFields(updated));
      setFeedback({ type: "success", text: "Данные канала сохранены.", section: "information" });
    } catch (error) {
      setFeedback({ type: "error", text: getErrorMessage(error), section: "information" });
    }
  };

  const changeImage = async (kind: ChannelImageKind, file?: File) => {
    setFeedback(null);
    try {
      await changes.mutateAsync(file ? { action: "upload", kind, file } : { action: "remove", kind });
      setFile(kind, null);
      const text =
        kind === "avatar"
          ? file
            ? "Аватар сохранён."
            : "Аватар удалён."
          : file
            ? "Обложка сохранена."
            : "Обложка удалена.";
      setFeedback({ type: "success", text, section: "media" });
    } catch (error) {
      setFeedback({ type: "error", text: getErrorMessage(error), section: "media" });
    }
  };

  const renderFeedback = (section: Feedback["section"]) => {
    if (feedback?.section !== section) return null;
    return (
      <p className={workspace[feedback.type]} role={feedback.type === "error" ? "alert" : "status"}>
        {feedback.text}
      </p>
    );
  };

  return (
    <div className={styles.settings}>
      <div className={workspace.stack}>
        <section aria-busy={changes.isPending} aria-labelledby="studio-channel-branding" className={workspace.panel}>
          <div className={workspace.sectionHeading}>
            <h2 id="studio-channel-branding">Оформление канала</h2>
            <p className={workspace.muted}>Выбранные изображения появятся в предпросмотре перед сохранением.</p>
          </div>
          <div className={styles.mediaGrid}>
            {imageKinds.map((kind) => (
              <ChannelImageEditor
                busy={changes.isPending}
                file={files[kind]}
                hasImage={Boolean(kind === "avatar" ? channel.avatarUrl : channel.bannerUrl)}
                key={kind}
                kind={kind}
                onRemove={() => void changeImage(kind)}
                onSelect={(file) => setFile(kind, file)}
                onUpload={(file) => void changeImage(kind, file)}
                source={kind === "avatar" ? preview.avatarUrl : preview.bannerUrl}
              />
            ))}
          </div>
          {changes.isPending && changes.variables?.action !== "update" && <p role="status">Обновляем оформление…</p>}
          {renderFeedback("media")}
        </section>

        <ChannelInfoForm
          busy={changes.isPending}
          dirty={dirty}
          onChange={(fields) => {
            setDraft(fields);
            if (feedback?.section === "information") setFeedback(null);
          }}
          onSave={(fields) => void saveFields(fields)}
          values={draft}
        />
        {renderFeedback("information")}
      </div>

      <section aria-labelledby="studio-channel-preview" className={styles.section}>
        <h2 id="studio-channel-preview">Предпросмотр канала</h2>
        <StudioChannelCard channel={preview} preview />
      </section>
    </div>
  );
};

export const StudioSettings = () => {
  const userId = useCurrentUser().data?.id ?? "";
  const channel = useQuery(channelOptions(userId));

  return (
    <div className={workspace.page}>
      <header>
        <h1>Настройки канала</h1>
        <p className={workspace.muted}>Измените оформление и информацию, которую видят посетители.</p>
      </header>
      {channel.isPending ? (
        <WorkspaceLoading label="Загрузка настроек канала" />
      ) : channel.isError ? (
        <WorkspaceError error={channel.error} onRetry={() => void channel.refetch()} />
      ) : (
        <ChannelSettings channel={channel.data} key={channel.data.id} userId={userId} />
      )}
    </div>
  );
};
