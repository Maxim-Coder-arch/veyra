import { Image, type ImageSource } from "expo-image";
import * as ImagePicker from "expo-image-picker";
import { ImageIcon, Trash2, Upload } from "lucide-react-native";
import { useState } from "react";
import { Pressable, Text, View } from "react-native";

import type {
  ChannelImageFile,
  ChannelImageKind,
} from "@/entities/channel";
import { colors, sizes } from "@/shared/config/theme";
import { workspace } from "@/shared/ui/workspace";

import { styles } from "./styles/channel-image-editor.styles";

const imageTypes = ["image/jpeg", "image/png", "image/webp"];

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

function getFileName(asset: ImagePicker.ImagePickerAsset, kind: ChannelImageKind) {
  if (asset.fileName) return asset.fileName;

  const fromUri = asset.uri.split("?")[0]?.split("/").pop();
  return fromUri || `${kind}.jpg`;
}

export function ChannelImageEditor({ kind, source, hasImage, file, busy, onSelect, onUpload, onRemove, }: {
  kind: ChannelImageKind;
  source: ImageSource | null;
  hasImage: boolean;
  file: ChannelImageFile | null;
  busy: boolean;
  onSelect: (file: ChannelImageFile | null) => void;
  onUpload: (file: ChannelImageFile) => void;
  onRemove: () => void;
}) {
  const [error, setError] = useState("");
  const heading = kind === "avatar" ? "Аватар" : "Обложка";
  const limit = kind === "avatar" ? 3 : 5;

  const choose = async () => {
    if (busy) return;
    setError("");

    try {
      const permission = await ImagePicker.requestMediaLibraryPermissionsAsync();

      if (!permission.granted) {
        setError("Разрешите доступ к галерее, чтобы выбрать изображение.");
        return;
      }

      const result = await ImagePicker.launchImageLibraryAsync({
        mediaTypes: ["images"],
        allowsEditing: true,
        aspect: kind === "avatar" ? [1, 1] : [16, 9],
        quality: 0.9,
      });

      if (result.canceled) return;

      const asset = result.assets[0];
      if (!asset) return;

      const name = getFileName(asset, kind);
      const type = resolveMimeType(asset.mimeType, name);

      if (!type) {
        setError(
          `Выберите JPEG, PNG или WebP размером до ${limit} МБ.`,
        );
        return;
      }

      const size = asset.fileSize ?? asset.file?.size;

      if (typeof size === "number" && size > limit * 1024 * 1024) {
        setError(
          `Выберите JPEG, PNG или WebP размером до ${limit} МБ.`,
        );
        return;
      }

      onSelect({ uri: asset.uri, name, type, file: asset.file });
    } catch {
      setError("Не удалось открыть галерею. Попробуйте ещё раз.");
    }
  };

  return (
    <View style={styles.editor}>
      <Text style={styles.heading}>{heading}</Text>

      <View
        style={[
          styles.frame,
          kind === "avatar" ? styles.frameAvatar : styles.frameBanner,
        ]}
      >
        {source ? (
          <Image
            accessibilityLabel={`${heading} канала`}
            contentFit="cover"
            source={source}
            style={styles.image}
            transition={150}
          />
        ) : (
          <ImageIcon color={colors.textTertiary} size={sizes.iconXl} />
        )}
      </View>

      <Text style={workspace.muted}>
        JPEG, PNG или WebP · до {limit} МБ
      </Text>

      <View style={styles.actions}>
        <Pressable
          accessibilityRole="button"
          disabled={busy}
          onPress={() => void choose()}
          style={({ pressed }) => [
            workspace.button,
            pressed && workspace.buttonPressed,
            busy && workspace.disabled,
          ]}
        >
          <Upload color={colors.textPrimary} size={sizes.iconSm} />
          <Text style={workspace.buttonText}>
            {hasImage || file ? "Заменить" : "Выбрать файл"}
          </Text>
        </Pressable>

        {file ? (
          <>
            <Pressable
              accessibilityRole="button"
              disabled={busy}
              onPress={() => {
                setError("");
                onUpload(file);
              }}
              style={({ pressed }) => [
                workspace.primary,
                pressed && workspace.primaryPressed,
                busy && workspace.disabled,
              ]}
            >
              <Text style={workspace.primaryText}>Сохранить фото</Text>
            </Pressable>

            <Pressable
              accessibilityRole="button"
              disabled={busy}
              onPress={() => {
                setError("");
                onSelect(null);
              }}
              style={({ pressed }) => [
                workspace.button,
                pressed && workspace.buttonPressed,
                busy && workspace.disabled,
              ]}
            >
              <Text style={workspace.buttonText}>Отмена</Text>
            </Pressable>
          </>
        ) : (
          hasImage && (
            <Pressable
              accessibilityLabel={
                kind === "avatar" ? "Удалить аватар" : "Удалить обложку"
              }
              accessibilityRole="button"
              disabled={busy}
              onPress={() => {
                setError("");
                onRemove();
              }}
              style={({ pressed }) => [
                workspace.iconButton,
                pressed && workspace.iconButtonPressed,
                busy && workspace.disabled,
              ]}
            >
              <Trash2 color={colors.textPrimary} size={sizes.iconSm} />
            </Pressable>
          )
        )}
      </View>

      {file && <Text style={workspace.muted}>{file.name}</Text>}

      {error.length > 0 && (
        <Text accessibilityRole="alert" style={workspace.error}>
          {error}
        </Text>
      )}
    </View>
  );
}
