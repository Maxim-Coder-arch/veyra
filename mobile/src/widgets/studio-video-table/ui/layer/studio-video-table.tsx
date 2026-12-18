import { Image } from "expo-image";
import { useRouter } from "expo-router";
import { Film, Pencil, Trash2 } from "lucide-react-native";
import { Pressable, Text, View } from "react-native";

import type { Category } from "@/entities/category";
import type { StudioVideo } from "@/entities/video/studio";
import { colors, sizes } from "@/shared/config/theme";
import { workspace } from "@/shared/ui/workspace";

import { styles } from "../styles/studio-video-table.styles";

function formatDate(value: string) {
  const date = new Date(value);

  if (Number.isNaN(date.getTime())) return "—";

  const day = String(date.getUTCDate()).padStart(2, "0");
  const month = String(date.getUTCMonth() + 1).padStart(2, "0");

  return `${day}.${month}.${date.getUTCFullYear()}`;
}

function formatNumber(value: number) {
  return String(value).replace(/\B(?=(\d{3})+(?!\d))/g, " ");
}

function isRemoteUrl(value: string | null): value is string {
  return Boolean(value && /^https?:\/\//i.test(value));
}

export function StudioVideoTable({
  items,
  categories,
  onDelete,
}: {
  items: StudioVideo[];
  categories: Category[];
  onDelete?: (video: StudioVideo) => void;
}) {
  const router = useRouter();
  const categoryNames = new Map(
    categories.map(({ id, name }) => [id, name]),
  );

  return (
    <View style={styles.container}>
      {items.map((video) => {
        const editUrl = `/studio/content/${encodeURIComponent(video.id)}`;

        return (
          <View key={video.id} style={styles.item}>
            <View style={styles.header}>
              <View style={styles.thumbnail}>
                {isRemoteUrl(video.thumbnailUrl) ? (
                  <Image
                    contentFit="cover"
                    source={{ uri: video.thumbnailUrl }}
                    style={styles.thumbnailImage}
                  />
                ) : (
                  <Film color={colors.textTertiary} size={sizes.iconMd} />
                )}
              </View>

              <Pressable
                accessibilityRole="link"
                onPress={() => router.push(editUrl)}
                style={{ flex: 1 }}
              >
                <Text style={styles.title}>{video.title}</Text>
              </Pressable>
            </View>

            <View style={styles.metaRow}>
              <Text style={styles.metaLabel}>Дата публикации</Text>
              <Text style={styles.metaValue}>
                {formatDate(video.createdAt)}
              </Text>
            </View>
            <View style={styles.metaRow}>
              <Text style={styles.metaLabel}>Категория</Text>
              <Text style={styles.metaValue}>
                {categoryNames.get(video.categoryId) ?? "—"}
              </Text>
            </View>
            <View style={styles.metaRow}>
              <Text style={styles.metaLabel}>Просмотры</Text>
              <Text style={styles.metaValue}>
                {formatNumber(video.viewsCount)}
              </Text>
            </View>

            <View style={styles.actions}>
              <Pressable
                accessibilityLabel={`Редактировать «${video.title}»`}
                accessibilityRole="button"
                onPress={() => router.push(editUrl)}
                style={({ pressed }) => [
                  workspace.iconButton,
                  pressed && workspace.iconButtonPressed,
                ]}
              >
                <Pencil color={colors.textPrimary} size={sizes.iconSm} />
              </Pressable>

              {onDelete && (
                <Pressable
                  accessibilityLabel={`Удалить «${video.title}»`}
                  accessibilityRole="button"
                  onPress={() => onDelete(video)}
                  style={({ pressed }) => [
                    workspace.iconButton,
                    styles.remove,
                    pressed && workspace.iconButtonPressed,
                  ]}
                >
                  <Trash2 color={colors.error} size={sizes.iconSm} />
                </Pressable>
              )}
            </View>
          </View>
        );
      })}
    </View>
  );
}
