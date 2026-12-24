import { Pressable, Text, View } from "react-native";

import type { StudioVideo } from "@/entities/video/studio";
import { Modal } from "@/shared/ui/modal";
import { getErrorMessage, workspace } from "@/shared/ui/workspace";

import { useDeleteStudioVideo } from "./use-video-changes";

export function DeleteVideoDialog({ userId, video, onClose, onDeleted, }: {
  userId: string;
  video: StudioVideo;
  onClose: () => void;
  onDeleted: () => void;
}) {
  const mutation = useDeleteStudioVideo(userId);

  return (
    <Modal
      onClose={() => {
        if (!mutation.isPending) onClose();
      }}
      open
      title="Удалить видео?"
    >
      <View style={workspace.sectionHeading}>
        <Text style={workspace.body}>
          Видео «{video.title}» и связанные с ним комментарии будут удалены без
          возможности восстановления.
        </Text>

        {mutation.isError && (
          <Text accessibilityRole="alert" style={workspace.error}>
            {getErrorMessage(mutation.error)}
          </Text>
        )}

        <View style={workspace.actions}>
          <Pressable
            accessibilityRole="button"
            disabled={mutation.isPending}
            onPress={onClose}
            style={({ pressed }) => [
              workspace.button,
              pressed && workspace.buttonPressed,
              mutation.isPending && workspace.disabled,
            ]}
          >
            <Text style={workspace.buttonText}>Отмена</Text>
          </Pressable>

          <Pressable
            accessibilityRole="button"
            accessibilityState={{
              disabled: mutation.isPending,
              busy: mutation.isPending,
            }}
            disabled={mutation.isPending}
            onPress={() =>
              mutation.mutate(video.id, { onSuccess: onDeleted })
            }
            style={({ pressed }) => [
              workspace.danger,
              pressed && workspace.dangerPressed,
              mutation.isPending && workspace.disabled,
            ]}
          >
            <Text style={workspace.dangerText}>
              {mutation.isPending ? "Удаляем…" : "Удалить видео"}
            </Text>
          </Pressable>
        </View>
      </View>
    </Modal>
  );
}
