"use client";

import { useQuery } from "@tanstack/react-query";

import { channelOptions } from "@/entities/channel";
import { ChannelLink } from "@/shared/ui/channel-link";

import { motion } from "framer-motion";
import { Camera, Save, Trash2, X } from "lucide-react";
import { useEffect, useRef, useState, type ChangeEvent } from "react";

import { ApiError } from "@/shared/api/http";
import { useAppReducedMotion } from "@/shared/model/appearance";
import { motionDuration, motionEase } from "@/shared/config/motion";
import { getInitials } from "@/shared/lib/user-initials";
import {
  useAvatarUrl,
  useDeleteAvatarMutation,
  useUploadAvatarMutation,
  type UserProfile,
} from "@/shared/model/profile";

import styles from "../../styles/profile-page.module.scss";

const MAX_AVATAR_SIZE = 3 * 1024 * 1024;
const ALLOWED_MIME_TYPES = new Set(["image/jpeg", "image/png", "image/webp"]);
const ALLOWED_EXTENSION = /\.(jpe?g|png|webp)$/i;

function validateAvatarFile(file: File): string | null {
  const isSupported = file.type
    ? ALLOWED_MIME_TYPES.has(file.type)
    : ALLOWED_EXTENSION.test(file.name);

  if (!isSupported) {
    return "Поддерживаются только изображения JPEG, PNG и WebP.";
  }

  if (file.size > MAX_AVATAR_SIZE) {
    return "Размер файла не должен превышать 3 МБ.";
  }

  return null;
}

export function ProfileAvatarEditor({ user, embedded = false }: { user: UserProfile; embedded?: boolean }) {
  const { data: channel } = useQuery(channelOptions(user.id));
  const Heading = embedded ? "h2" : "h1";
  const reducedMotion = useAppReducedMotion();
  const inputRef = useRef<HTMLInputElement>(null);
  const remoteAvatar = useAvatarUrl(user.avatarUrl);
  const uploadMutation = useUploadAvatarMutation();
  const deleteMutation = useDeleteAvatarMutation();

  const [pendingFile, setPendingFile] = useState<File | null>(null);
  const [previewUrl, setPreviewUrl] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);

  const isBusy = uploadMutation.isPending || deleteMutation.isPending;

  useEffect(() => {
    if (!pendingFile) {
      setPreviewUrl(null);
      return;
    }

    const url = URL.createObjectURL(pendingFile);
    setPreviewUrl(url);

    return () => URL.revokeObjectURL(url);
  }, [pendingFile]);

  function handleFileChange(event: ChangeEvent<HTMLInputElement>) {
    const file = event.target.files?.[0];
    event.target.value = "";

    if (!file) return;

    setNotice(null);

    const validationError = validateAvatarFile(file);
    if (validationError) {
      setError(validationError);
      return;
    }

    setError(null);
    setPendingFile(file);
  }

  async function handleUpload() {
    if (!pendingFile || isBusy) return;

    setError(null);
    setNotice(null);

    try {
      await uploadMutation.mutateAsync(pendingFile);
      setPendingFile(null);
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
      setPendingFile(null);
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
    setPendingFile(null);
    setError(null);
    setNotice(null);
  }

  const avatarSrc = previewUrl ?? remoteAvatar;

  return (
    <header className={styles["profileHeader"]}>
      <div className={styles["avatarRow"]}>
        <div className={styles["identity"]}>
          <ChannelLink channelId={channel?.id} className={styles["avatarFrame"]} label="Ваш канал">
            {avatarSrc ? (
              <motion.img
                alt="Аватар профиля"
                animate={{ opacity: 1 }}
                className={styles["avatarImage"]}
                initial={reducedMotion ? false : { opacity: 0 }}
                key={avatarSrc}
                src={avatarSrc}
                transition={{ duration: motionDuration.normal, ease: motionEase.out }}
              />
            ) : (
              <span aria-hidden="true">{getInitials(user.displayName, user.username)}</span>
            )}
          </ChannelLink>

          <div className={styles["identityText"]}>
            <p className={styles["profileLabel"]}>Мой профиль</p>
            <Heading><ChannelLink channelId={channel?.id}>{user.displayName || user.username}</ChannelLink></Heading>
            <p className={styles["handle"]}><ChannelLink channelId={channel?.id}>@{user.username}</ChannelLink></p>
          </div>
        </div>

        <div className={styles["avatarControls"]}>
          <div className={styles["avatarActions"]}>
            <input
              accept="image/jpeg,image/png,image/webp"
              hidden
              disabled={isBusy}
              onChange={handleFileChange}
              ref={inputRef}
              type="file"
            />
            <button
              className={styles["secondaryButton"]}
              disabled={isBusy}
              onClick={() => inputRef.current?.click()}
              type="button"
            >
              <Camera aria-hidden="true" />
              {pendingFile ? "Выбрать другое" : "Изменить фото"}
            </button>

            {pendingFile && (
              <>
                <button
                  aria-busy={uploadMutation.isPending}
                  className={styles["primaryButton"]}
                  disabled={isBusy}
                  onClick={handleUpload}
                  type="button"
                >
                  <Save aria-hidden="true" />
                  {uploadMutation.isPending ? "Сохраняем…" : "Сохранить аватар"}
                </button>
                <button
                  className={styles["secondaryButton"]}
                  disabled={isBusy}
                  onClick={handleCancel}
                  type="button"
                >
                  <X aria-hidden="true" />
                  Отмена
                </button>
              </>
            )}

            {!pendingFile && user.avatarUrl && (
              <button
                aria-busy={deleteMutation.isPending}
                className={styles["dangerButton"]}
                disabled={isBusy}
                onClick={handleDelete}
                type="button"
              >
                <Trash2 aria-hidden="true" />
                {deleteMutation.isPending ? "Удаляем…" : "Удалить аватар"}
              </button>
            )}
          </div>

          <p className={styles["hint"]}>
            {pendingFile ? pendingFile.name : "JPEG, PNG или WebP · до 3 МБ"}
          </p>
        </div>
      </div>

      {error && (
        <p className={`${styles["notice"]} ${styles["error"]}`} role="alert">
          {error}
        </p>
      )}
      {notice && (
        <p className={`${styles["notice"]} ${styles["success"]}`} role="status">
          {notice}
        </p>
      )}
    </header>
  );
}
