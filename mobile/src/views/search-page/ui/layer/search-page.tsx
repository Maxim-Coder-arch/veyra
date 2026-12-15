import { useRouter } from "expo-router";
import { Search } from "lucide-react-native";
import { useMemo, useState } from "react";
import { Pressable, ScrollView, Text, TextInput, View } from "react-native";

import { searchVideos } from "@/mocks/feed";
import { VideoCard } from "@/entities/video";

import { colors, sizes, spacing } from "@/shared/config/theme";
import { useAdaptiveGrid } from "@/shared/lib/use-adaptive-grid";
import { useFeedPalette } from "@/shared/model/appearance";

import { styles } from "../styles/search-page.styles";

export function SearchPage({ initialQuery = "" }: { initialQuery?: string }) {
  const router = useRouter();
  const palette = useFeedPalette();
  const [query, setQuery] = useState(initialQuery);
  const videos = useMemo(() => searchVideos(query), [query]);
  const { handleLayout, itemWidth } = useAdaptiveGrid({
    gap: spacing[3],
    minItemWidth: 160,
  });

  return (
    <ScrollView
      contentContainerStyle={styles.content}
      keyboardShouldPersistTaps="handled"
      showsVerticalScrollIndicator={false}
    >
      <View style={styles.searchBox}>
        <Search color={colors.textSecondary} size={sizes.iconMd} />

        <TextInput
          accessibilityLabel="Поиск видео"
          autoFocus
          onChangeText={setQuery}
          placeholder="Что хочешь посмотреть?"
          placeholderTextColor={colors.textSecondary}
          returnKeyType="search"
          style={styles.input}
          value={query}
        />
      </View>

      <Text style={styles.title}>
        {query.trim() ? `Поиск: ${query.trim()}` : "Поиск"}
      </Text>

      {videos.length > 0 ? (
        <View
          onLayout={handleLayout}
          style={[styles.grid, { columnGap: spacing[3], rowGap: spacing[4] }]}
        >
          {videos.map((video) => (
            <View
              key={video.id}
              style={itemWidth ? { width: itemWidth } : { width: "100%" }}
            >
              <VideoCard video={video} />
            </View>
          ))}
        </View>
      ) : (
        <View style={styles.empty}>
          <Text style={styles.emptyText}>
            {query.trim()
              ? "По этому запросу ничего не найдено. Попробуйте другой запрос."
              : "Введите запрос в строку поиска."}
          </Text>

          <Pressable
            accessibilityRole="link"
            onPress={() => router.push("/")}
          >
            <Text style={[styles.link, { color: palette.accent }]}>
              На главную
            </Text>
          </Pressable>
        </View>
      )}
    </ScrollView>
  );
}
