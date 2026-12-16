"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";

import { Bell, Download, LogOut } from "lucide-react";
import { useState } from "react";

import { useAuthStore } from "@/shared/model/auth";

import styles from "../../styles/app-header.module.scss";

function getInitials(displayName: string, username: string) {
  const source = displayName.trim() || username.trim();
  const parts = source.split(/\s+/).filter(Boolean);

  if (parts.length >= 2) {
    return `${parts[0][0]}${parts[1][0]}`.toUpperCase();
  }

  return source.slice(0, 2).toUpperCase();
}

export const HeaderActions = () => {
  const router = useRouter();
  const user = useAuthStore((state) => state.user);
  const status = useAuthStore((state) => state.status);
  const logout = useAuthStore((state) => state.logout);
  const [isLoggingOut, setIsLoggingOut] = useState(false);

  async function handleLogout() {
    if (isLoggingOut) return;

    setIsLoggingOut(true);

    try {
      await logout();
      router.push("/");
    } finally {
      setIsLoggingOut(false);
    }
  }

  return (
    <div className={styles["actions"]}>
      <Link
        aria-label="Скачать приложение"
        className={styles["actionIcon"]}
        href="/download"
      >
        <Download aria-hidden="true" />
      </Link>

      <Link
        aria-label="Уведомления"
        className={styles["actionIcon"]}
        href="/notifications"
      >
        <Bell aria-hidden="true" />
      </Link>

      <span aria-hidden="true" className={styles["divider"]} />

      {status === "loading" ? (
        <span aria-hidden="true" className={styles["authPlaceholder"]} />
      ) : user ? (
        <div className={styles["account"]}>
          <span className={styles["avatar"]} aria-hidden="true">
            {getInitials(user.displayName, user.username)}
          </span>
          <span className={styles["accountName"]} title={user.displayName || user.username}>
            {user.displayName || user.username}
          </span>
          <button
            aria-label="Выйти из аккаунта"
            aria-busy={isLoggingOut}
            className={styles["logout"]}
            disabled={isLoggingOut}
            onClick={handleLogout}
            title="Выйти"
            type="button"
          >
            <LogOut aria-hidden="true" />
          </button>
        </div>
      ) : (
        <>
          <Link className={styles["register"]} href="/auth/register">
            Зарегистрироваться
          </Link>

          <Link className={styles["login"]} href="/auth/login">
            Войти
          </Link>
        </>
      )}
    </div>
  );
};
