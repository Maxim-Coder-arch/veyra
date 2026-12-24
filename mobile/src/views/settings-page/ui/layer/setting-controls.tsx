import { Check, Save } from "lucide-react-native";

import { useState } from "react";

import { Pressable, Switch, Text, View } from "react-native";

import { colors, sizes } from "@/shared/config/theme";

import { useFeedPalette } from "@/shared/model/appearance";

import { getErrorMessage, workspace } from "@/shared/ui/workspace";

import { useSaveSettings } from "@/features/user-settings/use-save-settings";

import { styles } from "../styles/settings-page.styles";

export function SettingToggle({
  label,
  detail,
  checked,
  onChange,
  disabled = false,
}: {
  label: string;
  detail?: string;
  checked: boolean;
  onChange: (value: boolean) => void;
  disabled?: boolean;
}) {
  const palette = useFeedPalette();

  return (
    <View style={styles.settingRow}>
      <View style={styles.rowText}>
        <Text style={styles.rowLabel}>{label}</Text>
        {detail && <Text style={styles.rowDetail}>{detail}</Text>}
      </View>
      <Switch
        accessibilityLabel={label}
        disabled={disabled}
        onValueChange={onChange}
        thumbColor={checked ? palette.accent : colors.textSecondary}
        trackColor={{ false: colors.graphite600, true: palette.accent }}
        value={checked}
      />
    </View>
  );
}

export function SaveSettings({
  busy,
  dirty,
  saved,
  error,
  save,
}: {
  busy: boolean;
  dirty: boolean;
  saved: boolean;
  error: string | null;
  save: () => void;
}) {
  const disabled = busy || !dirty;

  return (
    <>
      {error && (
        <Text accessibilityRole="alert" style={workspace.error}>
          {error}
        </Text>
      )}
      {saved && (
        <Text style={workspace.success}>Изменения сохранены.</Text>
      )}
      <View style={workspace.actions}>
        <Pressable
          accessibilityRole="button"
          accessibilityState={{ disabled, busy }}
          disabled={disabled}
          onPress={save}
          style={({ pressed }) => [
            workspace.primary,
            pressed && workspace.primaryPressed,
            disabled && workspace.disabled,
          ]}
        >
          {saved ? (
            <Check color={colors.textInverse} size={sizes.iconSm} />
          ) : (
            <Save color={colors.textInverse} size={sizes.iconSm} />
          )}
          <Text style={workspace.primaryText}>
            {busy ? "Сохраняем…" : "Сохранить изменения"}
          </Text>
        </Pressable>
      </View>
    </>
  );
}

export function useSettingsDraft<T extends object>(
  values: T,
  resource: Parameters<typeof useSaveSettings<T>>[0],
  userId: string,
) {
  const [draft, setDraft] = useState<Partial<T>>({});
  const mutation = useSaveSettings(resource, userId);

  function setValue<K extends keyof T>(key: K, value: T[K]) {
    if (mutation.isPending) return;

    setDraft((current) => {
      const updated = { ...current };

      if (value === values[key]) delete updated[key];
      else updated[key] = value;

      return updated;
    });

    mutation.reset();
  }

  const dirty = Object.keys(draft).length > 0;

  return {
    values: { ...values, ...draft },
    setValue,
    save: () => {
      if (dirty && !mutation.isPending) {
        mutation.mutate(draft, { onSuccess: () => setDraft({}) });
      }
    },
    busy: mutation.isPending,
    dirty,
    saved: mutation.isSuccess,
    error: mutation.isError ? getErrorMessage(mutation.error) : null,
  };
}
