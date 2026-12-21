"use client";

import { useQuery } from "@tanstack/react-query";
import { motion, useReducedMotion } from "framer-motion";
import { ArrowUpRight, Clapperboard, LayoutDashboard, PanelLeftClose, PanelLeftOpen, Settings2 } from "lucide-react";
import Link from "next/link";
import { usePathname } from "next/navigation";
import { useState, type ReactNode } from "react";

import { channelOptions, useChannelImage, type ChannelInfo } from "@/entities/channel";
import { motionDuration, motionEase, motionOffset } from "@/shared/config/motion";
import { getInitials } from "@/shared/lib/user-initials";
import { useCurrentUser, type AuthUser } from "@/shared/model/auth";
import { ChannelLink } from "@/shared/ui/channel-link";
import { WorkspaceLoading, workspace } from "@/shared/ui/workspace";

import styles from "./studio-shell.module.scss";

const navigation = [
  { href: "/studio", label: "Обзор", icon: LayoutDashboard },
  { href: "/studio/content", label: "Контент", icon: Clapperboard },
  { href: "/studio/settings", label: "Настройки канала", icon: Settings2 },
] as const;

function StudioIdentity({ user, channel }: { user: AuthUser; channel?: ChannelInfo }) {
  const avatar = useChannelImage(channel?.avatarUrl ?? null);
  const name = channel?.name || user.displayName || user.username;

  return (
    <ChannelLink channelId={channel?.id} className={styles.identity} label={name}>
      <span className={styles.avatar}>
        {avatar ? <img alt="" src={avatar} /> : getInitials(name, user.username)}
      </span>
      <span className={styles.identityText}>
        <strong>{name}</strong>
        <span>@{channel?.slug ?? user.username}</span>
      </span>
    </ChannelLink>
  );
}

export function StudioShell({ children }: { children: ReactNode }) {
  const pathname = usePathname();
  const { data: user, isPending } = useCurrentUser();
  const { data: channel } = useQuery(channelOptions(user?.id ?? ""));
  const reducedMotion = useReducedMotion();
  const [collapsed, setCollapsed] = useState(false);
  const active = navigation.find(({ href }) =>
    href === pathname || (href !== "/studio" && pathname.startsWith(`${href}/`)),
  );

  return (
    <div className={styles.shell} data-collapsed={collapsed}>
      <aside className={styles.sidebar}>
        <div className={styles.brandRow}>
          <Link aria-label="Veyra Studio" className={styles.brand} href="/studio">
            <Clapperboard aria-hidden="true" className={styles.mark} />
            <span className={styles.navText}>Veyra <strong>Studio</strong></span>
          </Link>
          <button
            aria-label={collapsed ? "Развернуть меню" : "Свернуть меню"}
            aria-expanded={!collapsed}
            className={styles.collapse}
            onClick={() => setCollapsed((value) => !value)}
            type="button"
          >
            {collapsed ? <PanelLeftOpen aria-hidden="true" /> : <PanelLeftClose aria-hidden="true" />}
          </button>
        </div>

        <nav aria-label="Навигация Studio" className={styles.navigation}>
          {navigation.map(({ href, label, icon: Icon }) => (
            <Link
              aria-current={active?.href === href ? "page" : undefined}
              aria-label={label}
              className={styles.navLink}
              href={href}
              key={href}
              title={label}
            >
              <Icon aria-hidden="true" />
              <span className={styles.navText}>{label}</span>
            </Link>
          ))}
        </nav>

        <div className={styles.sidebarFooter}>
          <Link aria-label="Вернуться в Veyra" className={styles.navLink} href="/" title="Вернуться в Veyra">
            <ArrowUpRight aria-hidden="true" />
            <span className={styles.navText}>Вернуться в Veyra</span>
          </Link>
          {user && <StudioIdentity channel={channel} user={user} />}
        </div>
      </aside>

      <div className={styles.body}>
        <header className={styles.header}>
          <span>
            {active?.label ?? "Studio"}
            {active?.href === "/studio/content" && pathname !== active.href && <span className={styles.headerDetail}> / {pathname === "/studio/content/upload" ? "Загрузка" : "Редактирование"}</span>}
          </span>
          {user && <ChannelLink channelId={channel?.id} className={styles.headerUser}>{user.displayName || user.username}</ChannelLink>}
          <Link aria-label="Вернуться в Veyra" className={styles.mobileExit} href="/"><ArrowUpRight aria-hidden="true" /></Link>
        </header>

        <motion.main
          animate={{ opacity: 1, y: 0 }}
          className={styles.main}
          initial={reducedMotion ? false : { opacity: 0, y: motionOffset.sm }}
          key={pathname}
          transition={{ duration: reducedMotion ? 0 : motionDuration.fast, ease: motionEase.out }}
        >
          {isPending ? (
            <WorkspaceLoading label="Проверка сессии" />
          ) : user ? children : (
            <section className={workspace.panel}>
              <h1>Войдите в Veyra Studio</h1>
              <p className={workspace.muted}>Управление каналом и видео доступно после входа в аккаунт.</p>
              <div className={workspace.actions}>
                <Link className={workspace.primary} href="/auth/login">Войти в Veyra</Link>
              </div>
            </section>
          )}
        </motion.main>
      </div>
    </div>
  );
}
