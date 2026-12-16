"use client";

import Link from "next/link";

import { useQuery } from "@tanstack/react-query";
import { Calendar, Lock, Save } from "lucide-react";
import { useEffect, useState, type ChangeEvent, type FormEvent } from "react";

import { ApiError } from "@/shared/api/http";
import { useCurrentUser } from "@/shared/model/auth";
import {
  profileQueryOptions,
  useUpdateProfileMutation,
  type UserProfile,
} from "@/shared/model/profile";

import { ProfileAvatarEditor } from "./components/profile-avatar-editor";

import styles from "../styles/profile-page.module.scss";

interface ProfileFormState {
  displayName: string;
  username: string;
  description: string;
}

const createdAtFormatter = new Intl.DateTimeFormat("ru-RU", {
  day: "numeric",
  month: "long",
  year: "numeric",
  timeZone: "UTC",
});

function formatCreatedAt(value: string) {
  const date = new Date(value);
  return Number.isNaN(date.getTime()) ? value : createdAtFormatter.format(date);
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
    <header className={styles["heading"]}>
      <h1>Профиль</h1>
      <p>Управляйте публичной информацией и аватаром.</p>
    </header>
  );
}

export function ProfilePage() {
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
      <div className={styles["page"]}>
        <ProfileHeading />
        <div className={styles["state"]} role="status">
          Загружаем профиль…
        </div>
      </div>
    );
  }

  if (!authUser) {
    return (
      <div className={styles["page"]}>
        <ProfileHeading />
        <div className={styles["state"]}>
          <p>Требуется вход в аккаунт, чтобы открыть профиль.</p>
          <Link className={styles["primaryButton"]} href="/auth/login">
            Войти
          </Link>
        </div>
      </div>
    );
  }

  if (profileQuery.isError || !profile) {
    const errorMessage =
      profileQuery.error instanceof ApiError
        ? profileQuery.error.message
        : "Не удалось загрузить профиль. Попробуйте ещё раз.";

    return (
      <div className={styles["page"]}>
        <ProfileHeading />
        <div className={styles["state"]} role="alert">
          <p>{errorMessage}</p>
          <button
            className={styles["secondaryButton"]}
            onClick={() => profileQuery.refetch()}
            type="button"
          >
            Повторить
          </button>
        </div>
      </div>
    );
  }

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

    if (isSaving) return;

    const username = form.username.trim();
    const displayName = form.displayName.trim();
    const description = form.description.trim();

    if (username.length < 3 || username.length > 30) {
      setFormError("Имя пользователя должно содержать от 3 до 30 символов.");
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
    <div className={styles["page"]}>
      <ProfileHeading />

      <section aria-labelledby="profile-avatar-heading" className={styles["card"]}>
        <h2 id="profile-avatar-heading">Аватар</h2>
        <ProfileAvatarEditor user={profile} />
      </section>

      <section aria-labelledby="profile-info-heading" className={styles["card"]}>
        <h2 id="profile-info-heading">Основная информация</h2>

        <form className={styles["form"]} noValidate onSubmit={handleSubmit}>
          <div className={styles["fields"]}>
            <div className={styles["field"]}>
              <label htmlFor="profile-display-name">Отображаемое имя</label>
              <input
                autoComplete="name"
                className={styles["input"]}
                id="profile-display-name"
                maxLength={50}
                name="displayName"
                onChange={updateField}
                placeholder="Как вас называть"
                type="text"
                value={form.displayName}
              />
              <p className={styles["hint"]}>
                До 50 символов. Используется в профиле и на канале.
              </p>
            </div>

            <div className={styles["field"]}>
              <label htmlFor="profile-username">Имя пользователя</label>
              <input
                autoCapitalize="none"
                autoComplete="username"
                className={styles["input"]}
                id="profile-username"
                maxLength={30}
                name="username"
                onChange={updateField}
                placeholder="username"
                spellCheck={false}
                type="text"
                value={form.username}
              />
              <p className={styles["hint"]}>
                От 3 до 30 символов. Уникально без учёта регистра.
              </p>
            </div>

            <div className={styles["field"]}>
              <label htmlFor="profile-email">Email</label>
              <div className={styles["readOnlyWrap"]}>
                <input
                  className={styles["input"]}
                  id="profile-email"
                  readOnly
                  type="email"
                  value={profile.email}
                />
                <Lock aria-hidden="true" className={styles["readOnlyIcon"]} />
              </div>
              <p className={styles["hint"]}>Почту пока нельзя изменить.</p>
            </div>

            <div className={styles["field"]}>
              <label htmlFor="profile-created-at">Дата регистрации</label>
              <div className={styles["readOnlyWrap"]}>
                <input
                  className={styles["input"]}
                  id="profile-created-at"
                  readOnly
                  type="text"
                  value={formatCreatedAt(profile.createdAt)}
                />
                <Calendar aria-hidden="true" className={styles["readOnlyIcon"]} />
              </div>
            </div>

            <div className={`${styles["field"]} ${styles["fieldFull"]}`}>
              <label htmlFor="profile-description">Описание</label>
              <textarea
                className={styles["textarea"]}
                id="profile-description"
                maxLength={500}
                name="description"
                onChange={updateField}
                placeholder="Расскажите о себе"
                rows={4}
                value={form.description}
              />
              <span className={styles["counter"]}>{form.description.length} / 500</span>
            </div>
          </div>

          <div className={styles["formFooter"]}>
            <div aria-live="polite" className={styles["formNotice"]}>
              {formError && (
                <p className={`${styles["notice"]} ${styles["error"]}`} role="alert">
                  {formError}
                </p>
              )}
              {formNotice && (
                <p className={`${styles["notice"]} ${styles["success"]}`} role="status">
                  {formNotice}
                </p>
              )}
            </div>

            <button
              aria-busy={isSaving}
              className={styles["primaryButton"]}
              disabled={!isDirty || isSaving}
              type="submit"
            >
              <Save aria-hidden="true" />
              {isSaving ? "Сохраняем…" : "Сохранить изменения"}
            </button>
          </div>
        </form>
      </section>
    </div>
  );
}
