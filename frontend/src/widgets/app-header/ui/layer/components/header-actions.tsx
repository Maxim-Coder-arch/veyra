"use client";

import Link from "next/link";

import { Bell, Download } from "lucide-react";

import { useCurrentUser } from "@/shared/model/auth";

import { AccountPopover } from "./account-popover";

import styles from "../../styles/app-header.module.scss";

export const HeaderActions = () => {
  const { data: user, isPending } = useCurrentUser();

  return (
    <div className={styles["actions"]}>
      <Link
        aria-label="Скачать приложение"
        className={styles["actionIcon"]}
        href="/download"
      >
        <Download aria-hidden="true" />
      </Link>

      {user && (
        <Link
          aria-label="Уведомления"
          className={styles["actionIcon"]}
          href="/notifications"
        >
          <Bell aria-hidden="true" />
        </Link>
      )}

      <span aria-hidden="true" className={styles["divider"]} />

      {isPending ? (
        <span aria-hidden="true" className={styles["authPlaceholder"]} />
      ) : user ? (
        <AccountPopover user={user} />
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
