import { useState } from "react";

import { Pressable, Text, TextInput, View } from "react-native";

import type { AccountInfo } from "@/entities/user-settings";

import type { useAccountActions } from "@/features/user-settings/use-account-actions";

import { colors } from "@/shared/config/theme";

import { workspace } from "@/shared/ui/workspace";

import { AccountFeedback, useAccountFeedback, } from "./account-form-feedback";

import { styles } from "../styles/settings-page.styles";

type EmailActions = Pick<
  ReturnType<typeof useAccountActions>,
  "emailRequest" | "emailConfirm"
>;

export function AccountEmail({
  account,
  emailRequest,
  emailConfirm,
}: { account: AccountInfo } & EmailActions) {
  const [newEmail, setNewEmail] = useState("");
  const [currentPassword, setPassword] = useState("");
  const [token, setToken] = useState("");
  const feedback = useAccountFeedback();
  const busy = emailRequest.isPending || emailConfirm.isPending;

  const request = async () => {
    if (busy) return;

    const sent = await feedback.submit(
      () =>
        emailRequest.mutateAsync({
          newEmail: newEmail.trim(),
          currentPassword,
        }),
      "Код отправлен на новый адрес.",
    );

    emailRequest.reset();
    setPassword("");

    if (sent) {
      setNewEmail("");
      setToken("");
    }
  };

  const confirm = async () => {
    if (busy || !token.trim()) return;

    const confirmed = await feedback.submit(
      () => emailConfirm.mutateAsync(token.trim()),
      "Электронная почта изменена.",
    );

    emailConfirm.reset();

    if (confirmed) setToken("");
  };

  return (
    <View style={workspace.panel}>
      <Text style={workspace.sectionTitle}>Смена почты</Text>
      <Text style={styles.note}>
        Текущий адрес будет действовать, пока вы не введёте код из письма на
        новый адрес.
      </Text>

      {account.pendingEmail && (
        <View style={workspace.form}>
          <View style={workspace.field}>
            <Text style={workspace.label}>
              Код для {account.pendingEmail}
            </Text>
            <TextInput
              autoCapitalize="none"
              autoComplete="one-time-code"
              editable={!busy}
              onChangeText={setToken}
              placeholderTextColor={colors.textTertiary}
              style={[workspace.input, busy && workspace.inputDisabled]}
              value={token}
            />
          </View>
          <View style={workspace.actions}>
            <Pressable
              accessibilityRole="button"
              accessibilityState={{ disabled: busy, busy }}
              disabled={busy}
              onPress={() => void confirm()}
              style={({ pressed }) => [
                workspace.primary,
                pressed && workspace.primaryPressed,
                busy && workspace.disabled,
              ]}
            >
              <Text style={workspace.primaryText}>
                {emailConfirm.isPending ? "Проверяем…" : "Подтвердить почту"}
              </Text>
            </Pressable>
          </View>
        </View>
      )}

      <View style={workspace.form}>
        <View style={workspace.field}>
          <Text style={workspace.label}>Новая почта</Text>
          <TextInput
            autoCapitalize="none"
            autoComplete="email"
            editable={!busy}
            keyboardType="email-address"
            onChangeText={setNewEmail}
            placeholderTextColor={colors.textTertiary}
            style={[workspace.input, busy && workspace.inputDisabled]}
            value={newEmail}
          />
        </View>
        <View style={workspace.field}>
          <Text style={workspace.label}>Пароль для смены почты</Text>
          <TextInput
            autoCapitalize="none"
            autoComplete="current-password"
            editable={!busy}
            onChangeText={setPassword}
            placeholderTextColor={colors.textTertiary}
            secureTextEntry
            style={[workspace.input, busy && workspace.inputDisabled]}
            value={currentPassword}
          />
        </View>
        <View style={workspace.actions}>
          <Pressable
            accessibilityRole="button"
            accessibilityState={{ disabled: busy, busy }}
            disabled={busy}
            onPress={() => void request()}
            style={({ pressed }) => [
              workspace.button,
              pressed && workspace.buttonPressed,
              busy && workspace.disabled,
            ]}
          >
            <Text style={workspace.buttonText}>
              {emailRequest.isPending ? "Отправляем…" : "Отправить код"}
            </Text>
          </Pressable>
        </View>
      </View>

      <AccountFeedback status={feedback.status} />
    </View>
  );
}
