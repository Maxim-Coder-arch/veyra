import { useState } from "react";

import { Pressable, Text, TextInput, View } from "react-native";

import type { useAccountActions } from "@/features/user-settings/use-account-actions";

import { colors } from "@/shared/config/theme";

import { workspace } from "@/shared/ui/workspace";

import { AccountFeedback, useAccountFeedback, } from "./account-form-feedback";

import { styles } from "../styles/settings-page.styles";

export function AccountPassword({
  action,
}: {
  action: ReturnType<typeof useAccountActions>["password"];
}) {
  const [currentPassword, setCurrent] = useState("");
  const [newPassword, setNew] = useState("");
  const [confirmation, setConfirmation] = useState("");
  const feedback = useAccountFeedback();

  const save = async () => {
    if (action.isPending) return;

    if (
      !/\p{L}/u.test(newPassword) ||
      !/\p{Nd}/u.test(newPassword) ||
      newPassword.length < 15 ||
      newPassword.length > 128
    ) {
      feedback.setStatus({
        kind: "error",
        message:
          "Пароль должен содержать от 15 до 128 символов, включая буквы и цифры.",
      });
      return;
    }

    if (newPassword !== confirmation) {
      feedback.setStatus({
        kind: "error",
        message: "Пароли не совпадают.",
      });
      return;
    }

    const saved = await feedback.submit(
      () => action.mutateAsync({ currentPassword, newPassword }),
      "Пароль изменён. Остальные сессии завершены.",
    );

    action.reset();

    if (saved) {
      setCurrent("");
      setNew("");
      setConfirmation("");
    }
  };

  return (
    <View style={workspace.panel}>
      <Text style={workspace.sectionTitle}>Смена пароля</Text>
      <Text style={styles.note}>
        После смены пароля остальные сессии будут завершены. Попытка обновить
        такую сессию на другом устройстве может потребовать повторного входа и
        здесь.
      </Text>
      <View style={workspace.field}>
        <Text style={workspace.label}>Текущий пароль</Text>
        <TextInput
          autoCapitalize="none"
          autoComplete="current-password"
          editable={!action.isPending}
          onChangeText={setCurrent}
          placeholderTextColor={colors.textTertiary}
          secureTextEntry
          style={[
            workspace.input,
            action.isPending && workspace.inputDisabled,
          ]}
          value={currentPassword}
        />
      </View>
      <View style={workspace.field}>
        <Text style={workspace.label}>Новый пароль</Text>
        <TextInput
          autoCapitalize="none"
          autoComplete="new-password"
          editable={!action.isPending}
          maxLength={128}
          onChangeText={setNew}
          placeholderTextColor={colors.textTertiary}
          secureTextEntry
          style={[
            workspace.input,
            action.isPending && workspace.inputDisabled,
          ]}
          value={newPassword}
        />
        <Text style={workspace.hint}>
          15–128 символов, включая буквы и цифры.
        </Text>
      </View>
      <View style={workspace.field}>
        <Text style={workspace.label}>Повторите новый пароль</Text>
        <TextInput
          autoCapitalize="none"
          autoComplete="new-password"
          editable={!action.isPending}
          maxLength={128}
          onChangeText={setConfirmation}
          placeholderTextColor={colors.textTertiary}
          secureTextEntry
          style={[
            workspace.input,
            action.isPending && workspace.inputDisabled,
          ]}
          value={confirmation}
        />
      </View>
      <AccountFeedback status={feedback.status} />
      <View style={workspace.actions}>
        <Pressable
          accessibilityRole="button"
          accessibilityState={{
            disabled: action.isPending,
            busy: action.isPending,
          }}
          disabled={action.isPending}
          onPress={() => void save()}
          style={({ pressed }) => [
            workspace.button,
            pressed && workspace.buttonPressed,
            action.isPending && workspace.disabled,
          ]}
        >
          <Text style={workspace.buttonText}>
            {action.isPending ? "Сохраняем…" : "Изменить пароль"}
          </Text>
        </Pressable>
      </View>
    </View>
  );
}
