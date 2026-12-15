import { ArrowLeft, ArrowRight } from "lucide-react-native";
import { Pressable, Text, View } from "react-native";

import { colors, sizes } from "@/shared/config/theme";

import { useAuthForm } from "../../hooks/use-auth-form";
import type { AuthMode } from "../../model/types";
import { AuthField } from "./components/auth-field";
import { AuthFields } from "./components/auth-fields";
import { AuthMethodPicker } from "./components/auth-method-picker";
import { AuthProviderButtons } from "./components/auth-provider-buttons";

import { styles } from "../styles/auth-form.styles";

export function AuthForm({ mode }: { mode: AuthMode }) {
  const { method, step, email, phone, notice, selectMethod, editContact, previewProvider, handleSubmit, setEmail, setPhone } = useAuthForm(mode);
  const isCodeStep = step === "code";
  const submitLabel = isCodeStep
    ? "Подтвердить код"
    : method !== "password" ? "Получить код" : mode === "login" ? "Войти" : "Создать аккаунт";

  return (
    <View style={styles.access}>
      <AuthMethodPicker method={method} onChange={selectMethod} />

      <View style={styles.form}>
        <View style={styles.fields}>
          {isCodeStep ? (
            <>
              <AuthField
                autoFocus
                keyboardType="number-pad"
                label="Код подтверждения"
                maxLength={6}
                textContentType="oneTimeCode"
              />
              <Pressable accessibilityRole="button" onPress={editContact} style={styles.edit}>
                <ArrowLeft color={colors.textSecondary} size={sizes.iconSm} />
                <Text style={styles.editText}>
                  {method === "sms" ? "Изменить номер" : "Изменить почту"}
                </Text>
              </Pressable>
            </>
          ) : (
            <AuthFields
              email={email}
              method={method}
              mode={mode}
              onEmailChange={setEmail}
              onPhoneChange={setPhone}
              phone={phone}
            />
          )}
        </View>

        <Pressable accessibilityRole="button" onPress={handleSubmit} style={styles.submit}>
          <Text style={styles.submitText}>{submitLabel}</Text>
          <ArrowRight color={colors.textInverse} size={sizes.iconSm} />
        </Pressable>

        {notice?.target === "form" && <Text style={styles.notice}>{notice.text}</Text>}
      </View>

      <AuthProviderButtons onSelect={previewProvider} />

      {notice?.target === "provider" && <Text style={styles.notice}>{notice.text}</Text>}
    </View>
  );
}
