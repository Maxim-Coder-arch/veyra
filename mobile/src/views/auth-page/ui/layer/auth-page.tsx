import { Text, View } from "react-native";

import { AuthForm, type AuthMode } from "@/widgets/auth-form";

import { styles } from "../styles/auth-page.styles";

export function AuthPage({ mode }: { mode: AuthMode }) {
  const isLogin = mode === "login";

  return (
    <View style={styles.page}>
      <View style={styles.heading}>
        <Text accessibilityRole="header" style={styles.title}>
          {isLogin ? "Войти в Veyra" : "Создать аккаунт"}
        </Text>
        <Text style={styles.text}>
          {isLogin
            ? "Продолжи смотреть с того места, где остановился."
            : "Сохраняй видео и следи за любимыми авторами."}
        </Text>
      </View>

      <AuthForm mode={mode} />
    </View>
  );
}
