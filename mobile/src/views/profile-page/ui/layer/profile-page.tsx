import { useQuery } from "@tanstack/react-query";
import { useRouter } from "expo-router";
import { Calendar, Lock, Save } from "lucide-react-native";
import { useEffect, useState } from "react";
import {
  ActivityIndicator,
  Pressable,
  ScrollView,
  Text,
  TextInput,
  View,
} from "react-native";

import { ApiError } from "@/shared/api/http";
import type { UserProfile } from "@/shared/api/user-api";
import { colors, sizes } from "@/shared/config/theme";
import { useCurrentUser } from "@/shared/model/auth";
import {
  profileQueryOptions,
  useUpdateProfileMutation,
} from "@/shared/model/profile";

import { ProfileAvatarEditor } from "./components/profile-avatar-editor";
import { styles } from "../styles/profile-page.styles";

interface ProfileFormState {
  displayName: string;
  username: string;
  description: string;
}

const MONTHS_GENITIVE = [
  "января",
  "февраля",
  "марта",
  "апреля",
  "мая",
  "июня",
  "июля",
  "августа",
  "сентября",
  "октября",
  "ноября",
  "декабря",
];

function formatCreatedAt(value: string) {
  const date = new Date(value);

  if (Number.isNaN(date.getTime())) return value;

  return `${date.getUTCDate()} ${MONTHS_GENITIVE[date.getUTCMonth()]} ${date.getUTCFullYear()}`;
}

function toFormState(profile: UserProfile): ProfileFormState {
  return {
    displayName: profile.displayName,
    username: profile.username,
    description: profile.description ?? "",
  };
}

function ProfileHeading() {
  return (
    <View style={styles.heading}>
      <Text style={styles.title}>Профиль</Text>
      <Text style={styles.subtitle}>
        Управляйте публичной информацией и аватаром.
      </Text>
    </View>
  );
}

export function ProfilePage() {
  const router = useRouter();
  const { data: authUser, isPending: isAuthPending } = useCurrentUser();
  const profileQuery = useQuery({
    ...profileQueryOptions,
    enabled: !isAuthPending && Boolean(authUser),
  });
  const updateMutation = useUpdateProfileMutation();

  const [form, setForm] = useState<ProfileFormState>({
    displayName: "",
    username: "",
    description: "",
  });
  const [hydratedUserId, setHydratedUserId] = useState<string | null>(null);
  const [formError, setFormError] = useState<string | null>(null);
  const [formNotice, setFormNotice] = useState<string | null>(null);

  const profile = profileQuery.data;

  useEffect(() => {
    if (profile && hydratedUserId !== profile.id) {
      setForm(toFormState(profile));
      setHydratedUserId(profile.id);
      setFormError(null);
      setFormNotice(null);
    }
  }, [profile, hydratedUserId]);

  if (isAuthPending || (authUser && profileQuery.isPending)) {
    return (
      <ScrollView contentContainerStyle={styles.content} showsVerticalScrollIndicator={false}>
        <ProfileHeading />
        <View style={styles.state}>
          <View style={styles.row}>
            <ActivityIndicator color={colors.lime500} size="small" />
            <Text style={styles.stateText}>Загружаем профиль…</Text>
          </View>
        </View>
      </ScrollView>
    );
  }

  if (!authUser) {
    return (
      <ScrollView contentContainerStyle={styles.content} showsVerticalScrollIndicator={false}>
        <ProfileHeading />
        <View style={styles.state}>
          <Text style={styles.stateText}>
            Требуется вход в аккаунт, чтобы открыть профиль.
          </Text>
          <Pressable
            accessibilityRole="button"
            onPress={() => router.push("/auth/login")}
            style={({ pressed }) => [
              styles.primaryButton,
              pressed && styles.primaryButtonPressed,
            ]}
          >
            <Text style={styles.primaryButtonText}>Войти</Text>
          </Pressable>
        </View>
      </ScrollView>
    );
  }

  if (profileQuery.isError || !profile) {
    const errorMessage =
      profileQuery.error instanceof ApiError
        ? profileQuery.error.message
        : "Не удалось загрузить профиль. Попробуйте ещё раз.";

    return (
      <ScrollView contentContainerStyle={styles.content} showsVerticalScrollIndicator={false}>
        <ProfileHeading />
        <View style={styles.state}>
          <Text style={styles.stateText}>{errorMessage}</Text>
          <Pressable
            accessibilityRole="button"
            onPress={() => profileQuery.refetch()}
            style={({ pressed }) => [
              styles.secondaryButton,
              pressed && styles.secondaryButtonPressed,
            ]}
          >
            <Text style={styles.secondaryButtonText}>Повторить</Text>
          </Pressable>
        </View>
      </ScrollView>
    );
  }

  const isDirty =
    form.displayName !== profile.displayName ||
    form.username !== profile.username ||
    form.description !== (profile.description ?? "");
  const isSaving = updateMutation.isPending;
  const submitDisabled = !isDirty || isSaving;

  function updateField(field: keyof ProfileFormState, value: string) {
    setForm((current) => ({ ...current, [field]: value }));

    if (formError) setFormError(null);
    if (formNotice) setFormNotice(null);
  }

  async function handleSubmit() {
    if (isSaving) return;

    const username = form.username.trim();
    const displayName = form.displayName.trim();
    const description = form.description.trim();

    if (username.length < 3 || username.length > 30) {
      setFormError(
        "Имя пользователя должно содержать от 3 до 30 символов.",
      );
      setFormNotice(null);
      return;
    }

    if (displayName.length > 50) {
      setFormError("Отображаемое имя должно содержать не более 50 символов.");
      setFormNotice(null);
      return;
    }

    if (description.length > 500) {
      setFormError("Описание должно содержать не более 500 символов.");
      setFormNotice(null);
      return;
    }

    setFormError(null);
    setFormNotice(null);

    try {
      const updated = await updateMutation.mutateAsync({
        username,
        displayName,
        description: description || null,
      });
      setForm(toFormState(updated));
      setFormNotice("Профиль сохранён.");
    } catch (caught) {
      setFormError(
        caught instanceof ApiError
          ? caught.message
          : "Не удалось сохранить профиль. Попробуйте ещё раз.",
      );
    }
  }

  return (
    <ScrollView
      contentContainerStyle={styles.content}
      keyboardShouldPersistTaps="handled"
      showsVerticalScrollIndicator={false}
    >
      <ProfileHeading />

      <View style={styles.card}>
        <Text style={styles.cardTitle}>Аватар</Text>
        <ProfileAvatarEditor user={profile} />
      </View>

      <View style={styles.card}>
        <Text style={styles.cardTitle}>Основная информация</Text>

        <View style={styles.form}>
          <View style={styles.fields}>
            <View style={styles.field}>
              <Text style={styles.label}>Отображаемое имя</Text>
              <TextInput
                accessibilityLabel="Отображаемое имя"
                autoComplete="name"
                maxLength={50}
                onChangeText={(value) => updateField("displayName", value)}
                placeholder="Как вас называть"
                placeholderTextColor={colors.textTertiary}
                style={styles.input}
                value={form.displayName}
              />
              <Text style={styles.hint}>
                До 50 символов. Используется в профиле и на канале.
              </Text>
            </View>

            <View style={styles.field}>
              <Text style={styles.label}>Имя пользователя</Text>
              <TextInput
                accessibilityLabel="Имя пользователя"
                autoCapitalize="none"
                autoComplete="username"
                autoCorrect={false}
                maxLength={30}
                onChangeText={(value) => updateField("username", value)}
                placeholder="username"
                placeholderTextColor={colors.textTertiary}
                style={styles.input}
                value={form.username}
              />
              <Text style={styles.hint}>
                От 3 до 30 символов. Уникально без учёта регистра.
              </Text>
            </View>

            <View style={styles.field}>
              <Text style={styles.label}>Email</Text>
              <View>
                <TextInput
                  accessibilityLabel="Email"
                  editable={false}
                  style={[styles.input, styles.inputReadOnly]}
                  value={profile.email}
                />
                <Lock
                  color={colors.textTertiary}
                  size={sizes.iconSm}
                  style={styles.readOnlyIcon}
                />
              </View>
              <Text style={styles.hint}>Почту пока нельзя изменить.</Text>
            </View>

            <View style={styles.field}>
              <Text style={styles.label}>Дата регистрации</Text>
              <View>
                <TextInput
                  accessibilityLabel="Дата регистрации"
                  editable={false}
                  style={[styles.input, styles.inputReadOnly]}
                  value={formatCreatedAt(profile.createdAt)}
                />
                <Calendar
                  color={colors.textTertiary}
                  size={sizes.iconSm}
                  style={styles.readOnlyIcon}
                />
              </View>
            </View>

            <View style={styles.field}>
              <Text style={styles.label}>Описание</Text>
              <TextInput
                accessibilityLabel="Описание"
                maxLength={500}
                multiline
                numberOfLines={4}
                onChangeText={(value) => updateField("description", value)}
                placeholder="Расскажите о себе"
                placeholderTextColor={colors.textTertiary}
                style={[styles.input, styles.textarea]}
                value={form.description}
              />
              <Text style={styles.counter}>{form.description.length} / 500</Text>
            </View>
          </View>

          <View style={styles.formFooter}>
            {formError && (
              <Text accessibilityRole="alert" style={[styles.notice, styles.error]}>
                {formError}
              </Text>
            )}
            {formNotice && (
              <Text style={[styles.notice, styles.success]}>{formNotice}</Text>
            )}

            <Pressable
              accessibilityRole="button"
              accessibilityState={{ disabled: submitDisabled, busy: isSaving }}
              disabled={submitDisabled}
              onPress={handleSubmit}
              style={({ pressed }) => [
                styles.primaryButton,
                pressed && styles.primaryButtonPressed,
                submitDisabled && styles.buttonDisabled,
              ]}
            >
              <Save color={colors.textInverse} size={sizes.iconSm} />
              <Text style={styles.primaryButtonText}>
                {isSaving ? "Сохраняем…" : "Сохранить изменения"}
              </Text>
            </Pressable>
          </View>
        </View>
      </View>
    </ScrollView>
  );
}
