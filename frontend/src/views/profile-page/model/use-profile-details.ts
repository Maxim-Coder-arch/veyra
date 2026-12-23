"use client";

import { useState, type ChangeEvent } from "react";

import { ApiError } from "@/shared/api/http";
import { useUpdateProfileMutation, type UserProfile } from "@/shared/model/profile";

interface ProfileFormState {
  displayName: string;
  username: string;
  description: string;
}

interface ProfileFormError {
  message: string;
  field?: keyof ProfileFormState;
}

function toFormState(profile: UserProfile): ProfileFormState {
  return {
    displayName: profile.displayName,
    username: profile.username,
    description: profile.description ?? "",
  };
}

export function useProfileDetails(profile: UserProfile) {
  const updateMutation = useUpdateProfileMutation();
  const [draft, setDraft] = useState<ProfileFormState | null>(null);
  const form = draft ?? toFormState(profile);
  const [formError, setFormError] = useState<ProfileFormError | null>(null);
  const [formNotice, setFormNotice] = useState<string | null>(null);

  const isDirty =
    form.displayName !== profile.displayName ||
    form.username !== profile.username ||
    form.description !== (profile.description ?? "");
  const isSaving = updateMutation.isPending;

  function updateField(event: ChangeEvent<HTMLInputElement | HTMLTextAreaElement>) {
    const { name, value } = event.target;
    setDraft((current) => ({ ...(current ?? toFormState(profile)), [name]: value }));

    if (formError) setFormError(null);
    if (formNotice) setFormNotice(null);
  }

  async function save() {
    if (!isDirty || isSaving) return false;

    const username = form.username.trim();
    const displayName = form.displayName.trim();
    const description = form.description.trim();

    if (username.length < 3 || username.length > 30) {
      setFormError({ field: "username", message: "Имя пользователя должно содержать от 3 до 30 символов." });
      setFormNotice(null);
      return false;
    }

    if (displayName.length > 50) {
      setFormError({ field: "displayName", message: "Отображаемое имя должно содержать не более 50 символов." });
      setFormNotice(null);
      return false;
    }

    if (description.length > 500) {
      setFormError({ field: "description", message: "Описание должно содержать не более 500 символов." });
      setFormNotice(null);
      return false;
    }

    setFormError(null);
    setFormNotice(null);

    try {
      const updated = await updateMutation.mutateAsync({
        username,
        displayName,
        description: description || null,
      });
      setDraft(toFormState(updated));
      setFormNotice("Профиль сохранён.");
      return true;
    } catch (caught) {
      setFormError({
        message: caught instanceof ApiError
          ? caught.message
          : "Не удалось сохранить профиль. Попробуйте ещё раз.",
      });
      return false;
    }
  }

  function reset() {
    setDraft(null);
    setFormError(null);
    setFormNotice(null);
  }

  return { form, formError, formNotice, isDirty, isSaving, updateField, save, reset };
}
