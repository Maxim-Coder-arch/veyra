import { useRouter } from "expo-router";
import { Pressable, Text, View } from "react-native";

import { useFeedPalette } from "@/shared/model/appearance";

import { styles } from "../styles/not-found-page.styles";

export function NotFoundPage() {
  const router = useRouter();
  const palette = useFeedPalette();

  return (
    <View style={styles.page}>
      <Text style={[styles.code, { color: palette.accent }]}>404</Text>
      <Text style={styles.title}>Страница не найдена</Text>
      <Text style={styles.text}>Ссылка устарела или адрес введён с ошибкой.</Text>

      <Pressable
        accessibilityRole="link"
        onPress={() => router.replace("/")}
        style={[styles.action, { backgroundColor: palette.accent }]}
      >
        <Text style={styles.actionText}>Вернуться на главную</Text>
      </Pressable>
    </View>
  );
}
