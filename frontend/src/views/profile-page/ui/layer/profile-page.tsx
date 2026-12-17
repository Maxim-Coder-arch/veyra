"use client";

import Link from "next/link";

import { useQuery } from "@tanstack/react-query";

import { ApiError } from "@/shared/api/http";
import { useCurrentUser } from "@/shared/model/auth";
import { profileQueryOptions } from "@/shared/model/profile";

import { ProfileAccountDetails } from "./components/profile-account-details";
import { ProfileAvatarEditor } from "./components/profile-avatar-editor";
import { ProfileDetailsForm } from "./components/profile-details-form";
import { ProfilePageSkeleton } from "./components/profile-page-skeleton";

import styles from "../styles/profile-page.module.scss";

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

  if (isAuthPending || (authUser && profileQuery.isPending)) {
    return <ProfilePageSkeleton />;
  }

  if (!authUser) {
    return (
      <div className={styles["page"]}>
        {!embedded && <ProfileHeading />}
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
        {!embedded && <ProfileHeading />}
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

  return (
    <div className={styles["page"]}>
      <ProfileAvatarEditor embedded={embedded} key={profile.id} user={profile} />

      <div className={embedded ? undefined : styles["details"]}>
        <ProfileDetailsForm key={profile.id} profile={profile} />
        {!embedded && <ProfileAccountDetails profile={profile} />}
      </div>
    </div>
  );
}
