"use client";

import { useEffect, useState, type ChangeEvent } from "react";

import { ApiError } from "@/shared/api/http";
import { useAvatarUrl, useDeleteAvatarMutation, useUploadAvatarMutation, type UserProfile } from "@/shared/model/profile";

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

export function useProfileAvatar(user: UserProfile) {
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

  return {
    avatarSrc, error, notice, pendingFile, isBusy,
    isUploading: uploadMutation.isPending, isDeleting: deleteMutation.isPending,
    handleFileChange, handleUpload, handleDelete, handleCancel,
  };
}
