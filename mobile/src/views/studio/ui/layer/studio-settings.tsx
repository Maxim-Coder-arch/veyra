import { useQuery } from "@tanstack/react-query";

import { useState } from "react";

import { Pressable, ScrollView, Text, View, } from "react-native";

import { channelOptions, type ChannelFields, type ChannelImageFile, type ChannelImageKind, type ChannelInfo, } from "@/entities/channel";

import { ChannelImageEditor } from "@/features/studio-channel/channel-image-editor";

import { ChannelInfoForm } from "@/features/studio-channel/channel-info-form";

import { useChannelChanges } from "@/features/studio-channel/use-channel-changes";

import { getMediaSource } from "@/shared/lib/media-source";

import { useCurrentUser } from "@/shared/model/auth";

import { getErrorMessage, WorkspaceError, WorkspaceLoading, workspace, } from "@/shared/ui/workspace";

import { StudioChannelCard } from "@/widgets/studio-channel-card";

import { styles } from "../styles/studio.styles";

const imageKinds = ["avatar", "banner"] as const;

function channelFields(channel: ChannelInfo): ChannelFields {
  return {
    name: channel.name,
    slug: channel.slug,
    description: channel.description,
  };
}

type Feedback = {
  type: "success" | "error";
  text: string;
  section: "media" | "information";
};

function ChannelSettings({
  channel,
  userId,
}: {
  channel: ChannelInfo;
  userId: string;
}) {
  const [draft, setDraft] = useState(() => channelFields(channel));
  const [files, setFiles] = useState<
    Record<ChannelImageKind, ChannelImageFile | null>
  >({ avatar: null, banner: null });
  const [feedback, setFeedback] = useState<Feedback | null>(null);
  const changes = useChannelChanges(userId);

  const dirty =
    draft.name !== channel.name ||
    draft.slug !== channel.slug ||
    (draft.description ?? "") !== (channel.description ?? "");

  const preview: ChannelInfo = {
    ...channel,
    ...draft,
    avatarUrl: files.avatar?.uri ?? channel.avatarUrl,
    bannerUrl: files.banner?.uri ?? channel.bannerUrl,
  };

  function setFile(kind: ChannelImageKind, file: ChannelImageFile | null) {
    setFiles((current) => ({ ...current, [kind]: file }));

    if (feedback?.section === "media") setFeedback(null);
  }

  const saveFields = async (fields: ChannelFields) => {
    setFeedback(null);

    try {
      const updated = await changes.mutateAsync({
        action: "update",
        fields,
      });
      setDraft(channelFields(updated));
      setFeedback({
        type: "success",
        text: "Данные канала сохранены.",
        section: "information",
      });
    } catch (error) {
      setFeedback({
        type: "error",
        text: getErrorMessage(error),
        section: "information",
      });
    }
  };

  const changeImage = async (
    kind: ChannelImageKind,
    file?: ChannelImageFile,
  ) => {
    setFeedback(null);

    try {
      await changes.mutateAsync(
        file
          ? { action: "upload", kind, file }
          : { action: "remove", kind },
      );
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
      setFeedback({
        type: "error",
        text: getErrorMessage(error),
        section: "media",
      });
    }
  };

  function renderFeedback(section: Feedback["section"]) {
    if (feedback?.section !== section) return null;

    return (
      <Text
        accessibilityRole={feedback.type === "error" ? "alert" : "text"}
        style={
          feedback.type === "error" ? workspace.error : workspace.success
        }
      >
        {feedback.text}
      </Text>
    );
  }

  return (
    <View style={styles.settings}>
      <View style={workspace.stack}>
        <View style={workspace.panel}>
          <View style={workspace.sectionHeading}>
            <Text style={workspace.sectionTitle}>
              Оформление канала
            </Text>
            <Text style={workspace.muted}>
              Выбранные изображения появятся в предпросмотре перед
              сохранением.
            </Text>
          </View>

          <View style={styles.mediaGrid}>
            {imageKinds.map((kind) => (
              <ChannelImageEditor
                busy={changes.isPending}
                file={files[kind]}
                hasImage={Boolean(
                  kind === "avatar"
                    ? channel.avatarUrl
                    : channel.bannerUrl,
                )}
                key={kind}
                kind={kind}
                onRemove={() => void changeImage(kind)}
                onSelect={(file) => setFile(kind, file)}
                onUpload={(file) => void changeImage(kind, file)}
                source={
                  files[kind]
                    ? { uri: files[kind]?.uri ?? "" }
                    : getMediaSource(
                        kind === "avatar"
                          ? channel.avatarUrl
                          : channel.bannerUrl,
                      )
                }
              />
            ))}
          </View>

          {changes.isPending &&
            changes.variables?.action !== "update" && (
              <Text style={workspace.muted}>
                Обновляем оформление…
              </Text>
            )}
          {renderFeedback("media")}
        </View>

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
      </View>

      <View style={styles.preview}>
        <Text style={styles.sectionTitle}>Предпросмотр канала</Text>
        <StudioChannelCard channel={preview} preview />
      </View>
    </View>
  );
}

export function StudioSettings() {
  const userId = useCurrentUser().data?.id ?? "";
  const channel = useQuery(channelOptions(userId));

  return (
    <ScrollView
      contentContainerStyle={styles.content}
      keyboardShouldPersistTaps="handled"
      showsVerticalScrollIndicator={false}
      style={styles.scroll}
    >
      <View style={styles.header}>
        <Text style={workspace.title}>Настройки канала</Text>
        <Text style={workspace.muted}>
          Измените оформление и информацию, которую видят посетители.
        </Text>
      </View>

      {channel.isPending ? (
        <WorkspaceLoading label="Загрузка настроек канала" />
      ) : channel.isError ? (
        <WorkspaceError
          error={channel.error}
          onRetry={() => void channel.refetch()}
        />
      ) : (
        <ChannelSettings
          channel={channel.data}
          key={channel.data.id}
          userId={userId}
        />
      )}
    </ScrollView>
  );
}
