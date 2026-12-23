"use client";

import Link from "next/link";

import { useQuery } from "@tanstack/react-query";

import { ApiError } from "@/shared/api/http";
import { useCurrentUser } from "@/shared/model/auth";
import { profileQueryOptions } from "@/shared/model/profile";

import { ProfileAvatarEditor } from "./components/profile-avatar-editor";
import { ProfileDetailsForm } from "./components/profile-details-form";
import { ProfilePageSkeleton } from "./components/profile-page-skeleton";
import { ProfileWorkspace } from "./profile-workspace";

import embeddedStyles from "../styles/profile-page.module.scss";
import styles from "../styles/profile-workspace.module.scss";

function ProfileHeading() {
  return (
    <header className={styles["heading"]}>
      <h1>Профиль</h1>
      <p>Управляйте публичной информацией и аватаром.</p>
    </header>
  );
}

export function ProfilePage({ embedded = false }: { embedded?: boolean }) {
  const { data: authUser, isPending: isAuthPending } = useCurrentUser();
  const profileQuery = useQuery({
    ...profileQueryOptions,
    enabled: !isAuthPending && Boolean(authUser),
  });
  const profile = profileQuery.data;
  const pageStyles = embedded ? embeddedStyles : styles;

  if (isAuthPending || (authUser && profileQuery.isPending)) {
    return <ProfilePageSkeleton embedded={embedded} />;
  }

  if (!authUser) {
    return (
      <div className={pageStyles.page}>
        {!embedded && <ProfileHeading />}
        <div className={pageStyles.state}>
          <p>Требуется вход в аккаунт, чтобы открыть профиль.</p>
          <Link className={pageStyles.primaryButton} href="/auth/login">
            Войти
          </Link>
        </div>
      </div>
    );
  }

  if (!profile || (embedded && profileQuery.isError)) {
    const errorMessage =
      profileQuery.error instanceof ApiError
        ? profileQuery.error.message
        : "Не удалось загрузить профиль. Попробуйте ещё раз.";

    return (
      <div className={pageStyles.page}>
        {!embedded && <ProfileHeading />}
        <div className={pageStyles.state} role="alert">
          <p>{errorMessage}</p>
          <button
            className={pageStyles.secondaryButton}
            onClick={() => profileQuery.refetch()}
            type="button"
          >
            Повторить
          </button>
        </div>
      </div>
    );
  }

  if (!embedded) return <ProfileWorkspace key={profile.id} profile={profile} />;

  return (
    <div className={embeddedStyles.page}>
      <ProfileAvatarEditor embedded key={profile.id} user={profile} />
      <ProfileDetailsForm key={profile.id} profile={profile} />
    </div>
  );
}
