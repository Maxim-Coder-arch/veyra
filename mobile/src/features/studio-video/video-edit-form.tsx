import { Save } from "lucide-react-native";
import { useState } from "react";
import { Pressable, Text, TextInput, View } from "react-native";

import type { Category } from "@/entities/category";
import type { StudioVideo, VideoFields, } from "@/entities/video/studio";
import { colors, sizes } from "@/shared/config/theme";
import { SelectMenu } from "@/shared/ui/select-menu";
import { getErrorMessage, workspace, } from "@/shared/ui/workspace";

import { useUnsavedVideo } from "./use-unsaved-video";
import { useUpdateStudioVideo } from "./use-video-changes";

const TITLE_LIMIT = 200;
const DESCRIPTION_LIMIT = 5000;
const URL_LIMIT = 2000;

function toFields(video: StudioVideo): VideoFields {
  return {
    title: video.title,
    description: video.description,
    videoUrl: video.videoUrl,
    thumbnailUrl: video.thumbnailUrl,
    categoryId: video.categoryId,
  };
}

function isHttpUrl(value: string) {
  if (!/^https?:\/\//i.test(value)) return false;

  try {
    return Boolean(new URL(value).hostname);
  } catch {
    return false;
  }
}

export function VideoEditForm({
  userId,
  video,
  categories,
}: {
  userId: string;
  video: StudioVideo;
  categories: Category[];
}) {
  const update = useUpdateStudioVideo(userId, video.id);
  const [values, setValues] = useState(() => toFields(video));
  const [original, setOriginal] = useState(() => toFields(video));
  const [feedback, setFeedback] = useState<{
    type: "error" | "success";
    text: string;
  } | null>(null);

  const dirty =
    values.title !== original.title ||
    values.description !== original.description ||
    values.videoUrl !== original.videoUrl ||
    values.thumbnailUrl !== original.thumbnailUrl ||
    values.categoryId !== original.categoryId;

  useUnsavedVideo(dirty);

  const categoryOptions = [
    { value: "", label: "Выберите категорию" },
    ...categories.map(({ id, name }) => ({ value: id, label: name })),
  ];

  function setField<K extends keyof VideoFields>(
    name: K,
    value: VideoFields[K],
  ) {
    setValues((current) => ({ ...current, [name]: value }));
    setFeedback(null);
  }

  const save = async () => {
    if (!dirty || update.isPending) return;

    const fields = {
      title: values.title.trim(),
      description: values.description.trim(),
      videoUrl: values.videoUrl.trim(),
      thumbnailUrl: values.thumbnailUrl?.trim() || null,
      categoryId: values.categoryId,
    };

    let error = "";

    if (!fields.title || fields.title.length > TITLE_LIMIT) {
      error = "Введите название до 200 символов.";
    } else if (fields.description.length > DESCRIPTION_LIMIT) {
      error = "Описание должно содержать не более 5000 символов.";
    } else if (
      fields.videoUrl.length > URL_LIMIT ||
      !isHttpUrl(fields.videoUrl)
    ) {
      error = "Укажите корректную ссылку на видео с http:// или https://.";
    } else if (
      fields.thumbnailUrl &&
      (fields.thumbnailUrl.length > URL_LIMIT ||
        !isHttpUrl(fields.thumbnailUrl))
    ) {
      error =
        "Укажите корректную ссылку на миниатюру с http:// или https://.";
    } else if (!categories.some(({ id }) => id === fields.categoryId)) {
      error = "Выберите категорию.";
    }

    if (error) {
      setFeedback({ type: "error", text: error });
      return;
    }

    setFeedback(null);

    try {
      const updated = toFields(await update.mutateAsync(fields));
      setValues(updated);
      setOriginal(updated);
      setFeedback({ type: "success", text: "Изменения сохранены." });
    } catch (caught) {
      setFeedback({ type: "error", text: getErrorMessage(caught) });
    }
  };

  return (
    <View style={workspace.panel}>
      <View style={workspace.field}>
        <Text style={workspace.label}>Название</Text>
        <TextInput
          editable={!update.isPending}
          maxLength={TITLE_LIMIT}
          onChangeText={(value) => setField("title", value)}
          placeholderTextColor={colors.textTertiary}
          style={[
            workspace.input,
            update.isPending && workspace.inputDisabled,
          ]}
          value={values.title}
        />
      </View>

      <View style={workspace.field}>
        <Text style={workspace.label}>Описание</Text>
        <TextInput
          editable={!update.isPending}
          maxLength={DESCRIPTION_LIMIT}
          multiline
          numberOfLines={6}
          onChangeText={(value) => setField("description", value)}
          placeholderTextColor={colors.textTertiary}
          style={[
            workspace.textarea,
            update.isPending && workspace.inputDisabled,
          ]}
          value={values.description}
        />
      </View>

      <View style={workspace.field}>
        <Text style={workspace.label}>Ссылка на видео</Text>
        <TextInput
          autoCapitalize="none"
          autoCorrect={false}
          editable={!update.isPending}
          keyboardType="url"
          maxLength={URL_LIMIT}
          onChangeText={(value) => setField("videoUrl", value)}
          placeholderTextColor={colors.textTertiary}
          style={[
            workspace.input,
            update.isPending && workspace.inputDisabled,
          ]}
          value={values.videoUrl}
        />
      </View>

      <View style={workspace.field}>
        <Text style={workspace.label}>Ссылка на миниатюру</Text>
        <TextInput
          autoCapitalize="none"
          autoCorrect={false}
          editable={!update.isPending}
          keyboardType="url"
          maxLength={URL_LIMIT}
          onChangeText={(value) =>
            setField("thumbnailUrl", value || null)
          }
          placeholderTextColor={colors.textTertiary}
          style={[
            workspace.input,
            update.isPending && workspace.inputDisabled,
          ]}
          value={values.thumbnailUrl ?? ""}
        />
      </View>

      <View style={workspace.field}>
        <Text style={workspace.label}>Категория</Text>
        <SelectMenu
          disabled={update.isPending}
          label="Категория"
          onChange={(categoryId) => setField("categoryId", categoryId)}
          options={categoryOptions}
          value={values.categoryId}
        />
      </View>

      {feedback && (
        <Text
          accessibilityRole={feedback.type === "error" ? "alert" : "text"}
          style={
            feedback.type === "error"
              ? workspace.error
              : workspace.success
          }
        >
          {feedback.text}
        </Text>
      )}

      <View style={workspace.actions}>
        <Pressable
          accessibilityRole="button"
          accessibilityState={{
            disabled: !dirty || update.isPending || !categories.length,
            busy: update.isPending,
          }}
          disabled={!dirty || update.isPending || !categories.length}
          onPress={() => void save()}
          style={({ pressed }) => [
            workspace.primary,
            pressed && workspace.primaryPressed,
            (!dirty || update.isPending || !categories.length) &&
              workspace.disabled,
          ]}
        >
          <Save color={colors.textInverse} size={sizes.iconSm} />
          <Text style={workspace.primaryText}>
            {update.isPending ? "Сохраняем…" : "Сохранить изменения"}
          </Text>
        </Pressable>
      </View>
    </View>
  );
}
