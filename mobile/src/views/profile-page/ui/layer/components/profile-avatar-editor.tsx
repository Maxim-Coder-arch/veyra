import { Image } from "expo-image";
import * as ImagePicker from "expo-image-picker";
import { Camera, Save, Trash2, X } from "lucide-react-native";
import { useState } from "react";
import { Pressable, Text, View } from "react-native";

import { ApiError } from "@/shared/api/http";
import type { AvatarUploadFile, UserProfile } from "@/shared/api/user-api";
import { colors, sizes } from "@/shared/config/theme";
import { getAvatarSource } from "@/shared/lib/avatar-source";
import { getInitials } from "@/shared/lib/user-initials";
import {
  useDeleteAvatarMutation,
  useUploadAvatarMutation,
} from "@/shared/model/profile";

import { styles } from "../../styles/profile-page.styles";

const MAX_AVATAR_SIZE = 3 * 1024 * 1024;

function resolveMimeType(
  mimeType: string | undefined,
  fileName: string,
): string | null {
  const normalized = mimeType?.toLowerCase();

  if (normalized === "image/jpeg" || normalized === "image/jpg") {
    return "image/jpeg";
  }

  if (normalized === "image/png" || normalized === "image/webp") {
    return normalized;
  }

  if (normalized) return null;

  if (/\.jpe?g$/i.test(fileName)) return "image/jpeg";
  if (/\.png$/i.test(fileName)) return "image/png";
  if (/\.webp$/i.test(fileName)) return "image/webp";

  return null;
}

function getFileName(asset: ImagePicker.ImagePickerAsset) {
  if (asset.fileName) return asset.fileName;

  const fromUri = asset.uri.split("?")[0]?.split("/").pop();
  return fromUri || "avatar.jpg";
}

export function ProfileAvatarEditor({ user }: { user: UserProfile }) {
  const uploadMutation = useUploadAvatarMutation();
  const deleteMutation = useDeleteAvatarMutation();

  const [pending, setPending] = useState<AvatarUploadFile | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);

  const isBusy = uploadMutation.isPending || deleteMutation.isPending;

  async function handlePick() {
    if (isBusy) return;

    setError(null);
    setNotice(null);

    try {
      const permission = await ImagePicker.requestMediaLibraryPermissionsAsync();

      if (!permission.granted) {
        setError("Разрешите доступ к галерее, чтобы выбрать изображение.");
        return;
      }

      const result = await ImagePicker.launchImageLibraryAsync({
        mediaTypes: ["images"],
        allowsEditing: true,
        aspect: [1, 1],
        quality: 0.9,
      });

      if (result.canceled) return;

      const asset = result.assets[0];
      if (!asset) return;

      const name = getFileName(asset);
      const type = resolveMimeType(asset.mimeType, name);

      if (!type) {
        setError("Поддерживаются только изображения JPEG, PNG и WebP.");
        return;
      }

      const size = asset.fileSize ?? asset.file?.size;

      if (typeof size === "number" && size > MAX_AVATAR_SIZE) {
        setError("Размер файла не должен превышать 3 МБ.");
        return;
      }

      setPending({ uri: asset.uri, name, type, file: asset.file });
    } catch {
      setError("Не удалось открыть галерею. Попробуйте ещё раз.");
    }
  }

  async function handleUpload() {
    if (!pending || isBusy) return;

    setError(null);
    setNotice(null);

    try {
      await uploadMutation.mutateAsync(pending);
      setPending(null);
      setNotice("Аватар обновлён.");
    } catch (caught) {
      setError(
        caught instanceof ApiError
          ? caught.message
          : "Не удалось загрузить аватар. Попробуйте ещё раз.",
      );
    }
  }

  async function handleDelete() {
    if (isBusy) return;

    setError(null);
    setNotice(null);

    try {
      await deleteMutation.mutateAsync();
      setPending(null);
      setNotice("Аватар удалён. Используется стандартное изображение.");
    } catch (caught) {
      setError(
        caught instanceof ApiError
          ? caught.message
          : "Не удалось удалить аватар. Попробуйте ещё раз.",
      );
    }
  }

  function handleCancel() {
    setPending(null);
    setError(null);
    setNotice(null);
  }

  const avatarSource = pending
    ? { uri: pending.uri }
    : getAvatarSource(user.avatarUrl);

  return (
    <View style={styles.avatarEditor}>
      <View style={styles.avatarRow}>
        <View style={styles.avatarFrame}>
          {avatarSource ? (
            <Image
              accessibilityLabel="Аватар профиля"
              contentFit="cover"
              source={avatarSource}
              style={styles.avatarImage}
              transition={150}
            />
          ) : (
            <Text style={styles.avatarInitials}>
              {getInitials(user.displayName, user.username)}
            </Text>
          )}
        </View>

        <View style={styles.avatarControls}>
          <View style={styles.avatarActions}>
            <Pressable
              accessibilityLabel="Выбрать изображение аватара"
              accessibilityRole="button"
              disabled={isBusy}
              onPress={handlePick}
              style={({ pressed }) => [
                styles.secondaryButton,
                pressed && styles.secondaryButtonPressed,
                isBusy && styles.buttonDisabled,
              ]}
            >
              <Camera color={colors.textPrimary} size={sizes.iconSm} />
              <Text style={styles.secondaryButtonText}>
                {pending ? "Выбрать другое" : "Выбрать изображение"}
              </Text>
            </Pressable>

            {pending && (
              <>
                <Pressable
                  accessibilityRole="button"
                  disabled={isBusy}
                  onPress={handleUpload}
                  style={({ pressed }) => [
                    styles.primaryButton,
                    pressed && styles.primaryButtonPressed,
                    isBusy && styles.buttonDisabled,
                  ]}
                >
                  <Save color={colors.textInverse} size={sizes.iconSm} />
                  <Text style={styles.primaryButtonText}>
                    {uploadMutation.isPending ? "Сохраняем…" : "Сохранить аватар"}
                  </Text>
                </Pressable>

                <Pressable
                  accessibilityRole="button"
                  disabled={isBusy}
                  onPress={handleCancel}
                  style={({ pressed }) => [
                    styles.secondaryButton,
                    pressed && styles.secondaryButtonPressed,
                    isBusy && styles.buttonDisabled,
                  ]}
                >
                  <X color={colors.textPrimary} size={sizes.iconSm} />
                  <Text style={styles.secondaryButtonText}>Отмена</Text>
                </Pressable>
              </>
            )}

            {!pending && user.avatarUrl && (
              <Pressable
                accessibilityRole="button"
                disabled={isBusy}
                onPress={handleDelete}
                style={({ pressed }) => [
                  styles.dangerButton,
                  pressed && styles.dangerButtonPressed,
                  isBusy && styles.buttonDisabled,
                ]}
              >
                <Trash2 color={colors.error} size={sizes.iconSm} />
                <Text style={styles.dangerButtonText}>
                  {deleteMutation.isPending ? "Удаляем…" : "Удалить аватар"}
                </Text>
              </Pressable>
            )}
          </View>

          <Text style={styles.hint}>
            JPEG, PNG или WebP · до 3 МБ.{" "}
            {pending
              ? `Выбран файл: ${pending.name}`
              : "После выбора файла появится превью."}
          </Text>
        </View>
      </View>

      {error && (
        <Text accessibilityRole="alert" style={[styles.notice, styles.error]}>
          {error}
        </Text>
      )}
      {notice && <Text style={[styles.notice, styles.success]}>{notice}</Text>}
    </View>
  );
}
