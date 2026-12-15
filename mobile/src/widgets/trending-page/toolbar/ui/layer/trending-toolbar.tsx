import { ArrowUpDown, Clapperboard } from "lucide-react-native";
import { Pressable, ScrollView, Text, View } from "react-native";

import { colors, sizes } from "@/shared/config/theme";
import { useFeedPalette } from "@/shared/model/appearance";
import { SelectMenu } from "@/shared/ui/select-menu";

import type {
  TrendingFormat,
  TrendingSort,
  TrendingToolbarProps,
} from "../../model/types";

import { styles } from "../styles/trending-toolbar.styles";

const formatOptions: readonly { value: TrendingFormat; label: string }[] = [
  { value: "all", label: "Все форматы" },
  { value: "video", label: "Видео" },
  { value: "short", label: "Shorts" },
];

const sortOptions: readonly { value: TrendingSort; label: string }[] = [
  { value: "views", label: "По просмотрам" },
  { value: "title", label: "По названию" },
  { value: "author", label: "По автору" },
];

export function TrendingToolbar({
  topics,
  topic,
  format,
  sort,
  onTopicChange,
  onFormatChange,
  onSortChange,
}: TrendingToolbarProps) {
  const palette = useFeedPalette();

  return (
    <View style={styles.toolbar}>
      <ScrollView
        contentContainerStyle={styles.topicsContent}
        horizontal
        showsHorizontalScrollIndicator={false}
      >
        {topics.map((item) => {
          const isActive = topic === item.id;

          return (
            <Pressable
              accessibilityRole="button"
              key={item.id}
              onPress={() => onTopicChange(item.id)}
              style={[
                styles.topic,
                isActive && { borderBottomColor: palette.accent },
              ]}
            >
              <Text
                style={[
                  styles.topicText,
                  { color: isActive ? colors.textPrimary : colors.textSecondary },
                ]}
              >
                {item.label}
              </Text>
            </Pressable>
          );
        })}
      </ScrollView>

      <View style={styles.controls}>
        <SelectMenu
          icon={<Clapperboard color={colors.textSecondary} size={sizes.iconSm} />}
          label="Формат"
          onChange={onFormatChange}
          options={formatOptions}
          value={format}
        />

        <SelectMenu
          icon={<ArrowUpDown color={colors.textSecondary} size={sizes.iconSm} />}
          label="Сортировка"
          onChange={onSortChange}
          options={sortOptions}
          value={sort}
        />
      </View>
    </View>
  );
}
