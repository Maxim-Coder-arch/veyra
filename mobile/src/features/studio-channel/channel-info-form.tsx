import { Save } from "lucide-react-native";
import { useState } from "react";
import { Pressable, Text, TextInput, View } from "react-native";

import type { ChannelFields } from "@/entities/channel";
import { colors, sizes } from "@/shared/config/theme";
import { workspace } from "@/shared/ui/workspace";

const nameLimit = 100;
const slugMinimum = 3;
const slugLimit = 50;
const descriptionLimit = 1000;
const slugPattern = /^[a-z0-9]+(?:-[a-z0-9]+)*$/;

export function ChannelInfoForm({ busy, dirty, values, onChange, onSave, }: {
  busy: boolean;
  dirty: boolean;
  values: ChannelFields;
  onChange: (fields: ChannelFields) => void;
  onSave: (fields: ChannelFields) => void;
}) {
  const [validation, setValidation] = useState("");

  function change(name: keyof ChannelFields, value: string) {
    setValidation("");
    onChange({ ...values, [name]: value });
  }

  function submit() {
    if (busy || !dirty) return;

    const name = values.name.trim();
    const slug = values.slug.trim().toLowerCase();
    const description = values.description?.trim() || null;

    if (!name || name.length > nameLimit) {
      setValidation("Введите название канала до 100 символов.");
    } else if (
      slug.length < slugMinimum ||
      slug.length > slugLimit ||
      !slugPattern.test(slug)
    ) {
      setValidation(
        "Slug должен содержать от 3 до 50 латинских букв, цифр или дефисов между словами.",
      );
    } else if (description && description.length > descriptionLimit) {
      setValidation("Описание канала должно содержать не более 1000 символов.");
    } else {
      setValidation("");
      onSave({ name, slug, description });
    }
  }

  return (
    <View style={workspace.panel}>
      <Text style={workspace.sectionTitle}>Основная информация</Text>

      <View style={workspace.field}>
        <Text style={workspace.label}>Название</Text>
        <TextInput
          editable={!busy}
          maxLength={nameLimit}
          onChangeText={(value) => change("name", value)}
          placeholderTextColor={colors.textTertiary}
          style={[workspace.input, busy && workspace.inputDisabled]}
          value={values.name}
        />
      </View>

      <View style={workspace.field}>
        <Text style={workspace.label}>Slug</Text>
        <TextInput
          autoCapitalize="none"
          autoCorrect={false}
          editable={!busy}
          maxLength={slugLimit}
          onChangeText={(value) => change("slug", value)}
          placeholderTextColor={colors.textTertiary}
          style={[workspace.input, busy && workspace.inputDisabled]}
          value={values.slug}
        />
        <Text style={workspace.hint}>
          Уникальное имя канала. Латиница, цифры и дефисы.
        </Text>
      </View>

      <View style={workspace.field}>
        <Text style={workspace.label}>Описание</Text>
        <TextInput
          editable={!busy}
          maxLength={descriptionLimit}
          multiline
          numberOfLines={5}
          onChangeText={(value) => change("description", value)}
          placeholderTextColor={colors.textTertiary}
          style={[workspace.textarea, busy && workspace.inputDisabled]}
          value={values.description ?? ""}
        />
      </View>

      {validation.length > 0 && (
        <Text accessibilityRole="alert" style={workspace.error}>
          {validation}
        </Text>
      )}

      <View style={workspace.actions}>
        <Pressable
          accessibilityRole="button"
          accessibilityState={{
            disabled: busy || !dirty,
            busy,
          }}
          disabled={busy || !dirty}
          onPress={submit}
          style={({ pressed }) => [
            workspace.primary,
            pressed && workspace.primaryPressed,
            (busy || !dirty) && workspace.disabled,
          ]}
        >
          <Save color={colors.textInverse} size={sizes.iconSm} />
          <Text style={workspace.primaryText}>
            {busy ? "Подождите…" : "Сохранить данные канала"}
          </Text>
        </Pressable>
      </View>
    </View>
  );
}
