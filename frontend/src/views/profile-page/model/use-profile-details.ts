"use client";

import { useState, type ChangeEvent, type FormEvent } from "react";

import { ApiError } from "@/shared/api/http";
import { useUpdateProfileMutation, type UserProfile } from "@/shared/model/profile";

interface ProfileFormState {
  displayName: string;
  username: string;
  description: string;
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
  const [form, setForm] = useState(() => toFormState(profile));
  const [formError, setFormError] = useState<string | null>(null);
  const [formNotice, setFormNotice] = useState<string | null>(null);

  const isDirty =
    form.displayName !== profile.displayName ||
    form.username !== profile.username ||
    form.description !== (profile.description ?? "");
  const isSaving = updateMutation.isPending;

  function updateField(event: ChangeEvent<HTMLInputElement | HTMLTextAreaElement>) {
    const { name, value } = event.target;
    setForm((current) => ({ ...current, [name]: value }));

    if (formError) setFormError(null);
    if (formNotice) setFormNotice(null);
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    if (!isDirty || isSaving) return false;

    const username = form.username.trim();
    const displayName = form.displayName.trim();
    const description = form.description.trim();

    if (username.length < 3 || username.length > 30) {
      setFormError("Имя пользователя должно содержать от 3 до 30 символов.");
      setFormNotice(null);
      return false;
    }

    if (displayName.length > 50) {
      setFormError("Отображаемое имя должно содержать не более 50 символов.");
      setFormNotice(null);
      return false;
    }

    if (description.length > 500) {
      setFormError("Описание должно содержать не более 500 символов.");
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
      setForm(toFormState(updated));
      setFormNotice("Профиль сохранён.");
      return true;
    } catch (caught) {
      setFormError(
        caught instanceof ApiError
          ? caught.message
          : "Не удалось сохранить профиль. Попробуйте ещё раз.",
      );
      return false;
    }
  }

  function reset() {
    setForm(toFormState(profile));
    setFormError(null);
    setFormNotice(null);
  }

  return { form, formError, formNotice, isDirty, isSaving, updateField, handleSubmit, reset };
}
