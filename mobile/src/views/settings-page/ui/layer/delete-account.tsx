import { useRouter } from "expo-router";

import { Trash2 } from "lucide-react-native";

import { useState } from "react";

import { Pressable, Text, TextInput, View } from "react-native";

import type { useAccountActions } from "@/features/user-settings/use-account-actions";

import { colors, sizes } from "@/shared/config/theme";

import { Modal } from "@/shared/ui/modal";

import { workspace } from "@/shared/ui/workspace";

import { AccountFeedback, useAccountFeedback,} from "./account-form-feedback";

import { styles } from "../styles/settings-page.styles";

const confirmationPhrase = "DELETE";

export function DeleteAccount({
  action,
}: {
  action: ReturnType<typeof useAccountActions>["accountDelete"];
}) {
  const router = useRouter();
  const [open, setOpen] = useState(false);
  const [password, setPassword] = useState("");
  const [confirmation, setConfirmation] = useState("");
  const feedback = useAccountFeedback();
  const canDelete =
    confirmation.trim() === confirmationPhrase &&
    password.length > 0 &&
    !action.isPending;

  function close() {
    if (action.isPending) return;

    setOpen(false);
    setPassword("");
    setConfirmation("");
    feedback.setStatus(null);
  }

  const remove = async () => {
    if (!canDelete) return;

    const deleted = await feedback.submit(
      () =>
        action.mutateAsync({
          password,
          confirmation: confirmation.trim(),
        }),
      "Аккаунт удалён.",
    );

    action.reset();

    if (deleted) router.replace("/");
  };

  return (
    <View style={workspace.panel}>
      <Text style={workspace.sectionTitle}>Удаление аккаунта</Text>
      <Text style={styles.note}>
        Профиль, канал, ваши видео и комментарии будут удалены без возможности
        восстановления.
      </Text>
      <View style={workspace.actions}>
        <Pressable
          accessibilityRole="button"
          onPress={() => setOpen(true)}
          style={({ pressed }) => [
            workspace.danger,
            pressed && workspace.dangerPressed,
          ]}
        >
          <Trash2 color={colors.error} size={sizes.iconSm} />
          <Text style={workspace.dangerText}>Удалить аккаунт</Text>
        </Pressable>
      </View>

      <Modal
        onClose={close}
        open={open}
        title="Удалить аккаунт навсегда?"
      >
        <View style={workspace.form}>
          <View style={workspace.field}>
            <Text style={workspace.label}>Пароль</Text>
            <TextInput
              autoCapitalize="none"
              autoComplete="current-password"
              editable={!action.isPending}
              onChangeText={setPassword}
              placeholderTextColor={colors.textTertiary}
              secureTextEntry
              style={[
                workspace.input,
                action.isPending && workspace.inputDisabled,
              ]}
              value={password}
            />
          </View>
          <View style={workspace.field}>
            <Text style={workspace.label}>
              Введите {confirmationPhrase} для подтверждения
            </Text>
            <TextInput
              autoCapitalize="characters"
              autoComplete="off"
              editable={!action.isPending}
              onChangeText={setConfirmation}
              placeholderTextColor={colors.textTertiary}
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
              disabled={action.isPending}
              onPress={close}
              style={({ pressed }) => [
                workspace.button,
                pressed && workspace.buttonPressed,
              ]}
            >
              <Text style={workspace.buttonText}>Отмена</Text>
            </Pressable>
            <Pressable
              accessibilityRole="button"
              accessibilityState={{
                disabled: !canDelete,
                busy: action.isPending,
              }}
              disabled={!canDelete}
              onPress={() => void remove()}
              style={({ pressed }) => [
                workspace.danger,
                pressed && workspace.dangerPressed,
                !canDelete && workspace.disabled,
              ]}
            >
              <Text style={workspace.dangerText}>
                {action.isPending ? "Удаляем…" : "Удалить навсегда"}
              </Text>
            </Pressable>
          </View>
        </View>
      </Modal>
    </View>
  );
}
