import { useQuery } from "@tanstack/react-query";

import { useRouter } from "expo-router";

import { ArrowLeft } from "lucide-react-native";

import { Pressable, ScrollView, Text, View,} from "react-native";

import { categoriesOptions } from "@/entities/category";

import { studioVideoOptions } from "@/entities/video/studio";

import { VideoEditForm } from "@/features/studio-video/video-edit-form";

import { ApiError } from "@/shared/api/http";

import { colors, sizes } from "@/shared/config/theme";

import { useCurrentUser } from "@/shared/model/auth";

import { WorkspaceError, WorkspaceLoading, workspace,} from "@/shared/ui/workspace";

import { styles } from "../styles/studio.styles";

export function StudioEditVideo({ id }: { id: string }) {
  const router = useRouter();
  const userId = useCurrentUser().data?.id ?? "";
  const video = useQuery(studioVideoOptions(userId, id));
  const categories = useQuery(categoriesOptions);

  return (
    <ScrollView
      contentContainerStyle={styles.content}
      keyboardShouldPersistTaps="handled"
      showsVerticalScrollIndicator={false}
      style={styles.scroll}
    >
      <View style={styles.header}>
        <View style={workspace.actions}>
          <Pressable
            accessibilityRole="button"
            onPress={() => router.replace("/studio/content")}
            style={({ pressed }) => [
              workspace.button,
              pressed && workspace.buttonPressed,
            ]}
          >
            <ArrowLeft color={colors.textPrimary} size={sizes.iconSm} />
            <Text style={workspace.buttonText}>
              К списку видео
            </Text>
          </Pressable>
        </View>
        <Text style={workspace.title}>Редактирование видео</Text>
        {video.data && (
          <Text style={workspace.muted}>{video.data.title}</Text>
        )}
      </View>

      {video.isPending || categories.isPending ? (
        <WorkspaceLoading label="Загрузка видео" rows={5} />
      ) : video.isError ? (
        video.error instanceof ApiError && video.error.status === 404 ? (
          <Text style={workspace.muted}>
            Видео не найдено или уже удалено.
          </Text>
        ) : (
          <WorkspaceError
            error={video.error}
            onRetry={() => void video.refetch()}
          />
        )
      ) : categories.isError ? (
        <WorkspaceError
          error={categories.error}
          onRetry={() => void categories.refetch()}
        />
      ) : (
        <>
          {!categories.data.length && (
            <Text style={workspace.muted}>
              На сервере пока нет доступных категорий.
            </Text>
          )}
          <VideoEditForm
            categories={categories.data}
            key={video.data.id}
            userId={userId}
            video={video.data}
          />
        </>
      )}
    </ScrollView>
  );
}
