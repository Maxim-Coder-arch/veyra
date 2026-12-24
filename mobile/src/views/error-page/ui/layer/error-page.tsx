import { Pressable, Text, View } from "react-native";

import { useFeedPalette } from "@/shared/model/appearance";

import { styles } from "../styles/error-page.styles";

export function ErrorPage({
  digest,
  onRetry,
}: {
  digest?: string;
  onRetry: () => void;
}) {
  const palette = useFeedPalette();

  return (
    <View style={styles.page}>
      <Text accessibilityRole="header" style={styles.title}>
        Не удалось загрузить страницу
      </Text>

      <Text style={styles.text}>Попробуйте повторить запрос ещё раз.</Text>

      {digest && <Text style={styles.text}>Код ошибки: {digest}</Text>}

      <Pressable
        accessibilityRole="button"
        onPress={onRetry}
        style={[styles.action, { backgroundColor: palette.accent }]}
      >
        <Text style={styles.actionText}>Повторить</Text>
      </Pressable>
    </View>
  );
}
