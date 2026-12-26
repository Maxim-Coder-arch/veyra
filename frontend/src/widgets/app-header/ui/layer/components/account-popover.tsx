"use client";

import Link from "next/link";
import { useQuery } from "@tanstack/react-query";

import { Clapperboard, LogOut, Settings, Tv, User } from "lucide-react";
import { useEffect, useRef, useState } from "react";

import { channelOptions } from "@/entities/channel";
import { ChannelLink } from "@/shared/ui/channel-link";
import { isChannelId } from "@/shared/config/navigation";
import { useLogoutMutation, type AuthUser } from "@/shared/model/auth";

import { AccountAvatar } from "./account-avatar";

import styles from "../../styles/app-header.module.scss";

const menuLinks = [
  { href: "/profile", label: "Мой аккаунт", icon: User },
  { href: "/studio", label: "Veyra Studio", icon: Clapperboard },
  { href: "/settings", label: "Настройки", icon: Settings },
] as const;

export function AccountPopover({ user }: { user: AuthUser }) {
  const [isOpen, setIsOpen] = useState(false);
  const { data: channel } = useQuery({ ...channelOptions(user.id), enabled: isOpen });
  const rootRef = useRef<HTMLDivElement>(null);
  const triggerRef = useRef<HTMLButtonElement>(null);
  const menuRef = useRef<HTMLDivElement>(null);
  const logoutMutation = useLogoutMutation();

  useEffect(() => {
    if (!isOpen) return;

    function handlePointerDown(event: PointerEvent) {
      if (!rootRef.current?.contains(event.target as Node)) {
        setIsOpen(false);
      }
    }

    function handleKeyDown(event: KeyboardEvent) {
      if (event.key === "Escape") {
        setIsOpen(false);
        triggerRef.current?.focus();
      }
    }

    document.addEventListener("pointerdown", handlePointerDown);
    document.addEventListener("keydown", handleKeyDown);

    return () => {
      document.removeEventListener("pointerdown", handlePointerDown);
      document.removeEventListener("keydown", handleKeyDown);
    };
  }, [isOpen]);

  useEffect(() => {
    if (isOpen) {
      menuRef.current?.querySelector<HTMLElement>('[role="menuitem"]')?.focus();
    }
  }, [isOpen]);

  async function handleLogout() {
    if (logoutMutation.isPending) return;

    try {
      await logoutMutation.mutateAsync();
    } catch {
      // Сессия очищается в onSettled мутации даже при ошибке запроса.
    } finally {
      setIsOpen(false);
    }
  }

  return (
    <div className={styles["accountMenu"]} ref={rootRef}>
      <button
        aria-controls="account-popover"
        aria-expanded={isOpen}
        aria-haspopup="menu"
        aria-label="Меню аккаунта"
        className={styles["accountTrigger"]}
        onClick={() => setIsOpen((open) => !open)}
        ref={triggerRef}
        type="button"
      >
        <AccountAvatar className={styles["avatar"]} user={user} />
      </button>

      {isOpen && (
        <div
          aria-label="Аккаунт"
          className={styles["popover"]}
          id="account-popover"
          ref={menuRef}
          role="menu"
        >
          <Link aria-label="Личный профиль" className={styles["popoverHeader"]} href="/profile"
            role="menuitem" onClick={() => setIsOpen(false)}>
            <AccountAvatar className={styles["popoverAvatar"]} user={user} />
            <span className={styles["popoverIdentity"]}>
              <span className={styles["popoverName"]}>{user.displayName || user.username}</span>
              <span className={styles["popoverUsername"]}>@{user.username}</span>
            </span>
          </Link>

          <span aria-hidden="true" className={styles["popoverDivider"]} />

          <div className={styles["popoverItems"]}>
            {isChannelId(channel?.id) && (
              <ChannelLink channelId={channel?.id} className={styles["menuItem"]} menuItem onClick={() => setIsOpen(false)}>
                <Tv aria-hidden="true" />
                <span>Мой канал</span>
              </ChannelLink>
            )}
            {menuLinks.map(({ href, label, icon: Icon }) => (
              <Link
                className={styles["menuItem"]}
                href={href}
                key={href}
                onClick={() => setIsOpen(false)}
                role="menuitem"
              >
                <Icon aria-hidden="true" />
                <span>{label}</span>
              </Link>
            ))}

            <button
              className={`${styles["menuItem"]} ${styles["menuItemDanger"]}`}
              disabled={logoutMutation.isPending}
              onClick={handleLogout}
              role="menuitem"
              type="button"
            >
              <LogOut aria-hidden="true" />
              <span>{logoutMutation.isPending ? "Выходим…" : "Выйти из аккаунта"}</span>
            </button>
          </div>
        </div>
      )}
    </div>
  );
}
