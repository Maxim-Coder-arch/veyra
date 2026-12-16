import { ArrowRight } from "lucide-react-native";
import { Pressable, Text, View } from "react-native";

import { colors, sizes } from "@/shared/config/theme";

import { useAuthForm } from "../../hooks/use-auth-form";
import type { AuthMode } from "../../model/types";
import { AuthFields } from "./components/auth-fields";

import { styles } from "../styles/auth-form.styles";

export function AuthForm({ mode }: { mode: AuthMode }) {
  const { values, error, isSubmitting, updateValue, handleSubmit } = useAuthForm(mode);
  const isLogin = mode === "login";
  const submitLabel = isSubmitting
    ? isLogin
      ? "Входим…"
      : "Создаём аккаунт…"
    : isLogin
      ? "Войти"
      : "Создать аккаунт";

  return (
    <View style={styles.access}>
      <View style={styles.form}>
        <View style={styles.fields}>
          <AuthFields
            disabled={isSubmitting}
            mode={mode}
            onChange={updateValue}
            values={values}
          />
        </View>

        <Pressable
          accessibilityRole="button"
          accessibilityState={{ disabled: isSubmitting, busy: isSubmitting }}
          disabled={isSubmitting}
          onPress={handleSubmit}
          style={[styles.submit, isSubmitting && styles.submitDisabled]}
        >
          <Text style={styles.submitText}>{submitLabel}</Text>
          <ArrowRight color={colors.textInverse} size={sizes.iconSm} />
        </Pressable>

        <View accessibilityLiveRegion="polite" style={styles.noticeArea}>
          {error && <Text style={styles.error}>{error}</Text>}
        </View>
      </View>
    </View>
  );
}
