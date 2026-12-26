"use client";

import { useQuery } from "@tanstack/react-query";
import { motion } from "framer-motion";
import {
  ArrowUpRight, AudioLines, BarChart3, Clapperboard, CloudUpload, LayoutDashboard,
  Menu, MessageSquare, MessageSquarePlus, Moon, PanelLeftClose, PanelLeftOpen, Settings2, Sun,
} from "lucide-react";
import Link from "next/link";
import { usePathname } from "next/navigation";
import { useState, type ReactNode } from "react";

import { channelOptions, useChannelImage, type ChannelInfo } from "@/entities/channel";
import { useThemeSelection } from "@/features/user-settings/theme-select";
import { ApiError } from "@/shared/api/http";
import { usesLightPalette } from "@/shared/config/navigation";
import { motionDuration, motionEase, motionOffset } from "@/shared/config/motion";
import { getInitials } from "@/shared/lib/user-initials";
import { useAppReducedMotion } from "@/shared/model/appearance";
import { useCurrentUser, type AuthUser } from "@/shared/model/auth";
import { useAvatarUrl } from "@/shared/model/profile";
import { ChannelLink } from "@/shared/ui/channel-link";
import { WorkspaceError, WorkspaceLoading, workspace } from "@/shared/ui/workspace";

import styles from "./studio-shell.module.scss";

const navigation = [
  { href: "/studio", label: "Панель управления", icon: LayoutDashboard },
  { href: "/studio/content", label: "Контент", icon: Clapperboard },
  { href: "/studio/analytics", label: "Аналитика", icon: BarChart3 },
  { href: "/studio/comments", label: "Комментарии", icon: MessageSquare },
  { href: "/studio/settings", label: "Настройки", icon: Settings2 },
] as const;

function StudioAvatar({ name, src }: { name: string; src: string | null }) {
  return (
    <span className={styles.avatar}>
      {getInitials(name, "V")}
      {src && <img alt="" key={src} src={src} onError={(event) => { event.currentTarget.hidden = true; }} />}
    </span>
  );
}

function StudioIdentity({ user, channel }: { user: AuthUser; channel: ChannelInfo }) {
  const avatar = useChannelImage(channel.avatarUrl, user.id);
  return (
    <ChannelLink channelId={channel.id} className={styles.identity} label={`Открыть канал «${channel.name}»`}>
      <StudioAvatar name={channel.name} src={avatar} />
      <span className={styles.identityText}><strong>{channel.name}</strong><span>@{channel.slug}</span></span>
      <ArrowUpRight aria-hidden="true" className={styles.identityArrow} />
    </ChannelLink>
  );
}

function StudioUser({ user }: { user: AuthUser }) {
  const avatar = useAvatarUrl(user.avatarUrl);
  const name = user.displayName || user.username;
  return <Link aria-label={`Профиль: ${name}`} href="/profile" title={name}><StudioAvatar name={name} src={avatar} /></Link>;
}

export function StudioShell({ children }: { children: ReactNode }) {
  const pathname = usePathname();
  const { data: user } = useCurrentUser();
  const channel = useQuery(channelOptions(user?.id ?? ""));
  const reducedMotion = useAppReducedMotion();
  const [collapsed, setCollapsed] = useState(false);
  const [mobileOpen, setMobileOpen] = useState(false);
  const appearance = useThemeSelection();
  const active = navigation.find(({ href }) =>
    href === pathname || (href !== "/studio" && pathname.startsWith(`${href}/`)),
  );

  function navLink({ href, label, icon: Icon }: (typeof navigation)[number]) {
    return (
      <Link aria-current={active?.href === href ? "page" : undefined} aria-label={label} className={styles.navLink}
        href={href} key={href} onClick={() => setMobileOpen(false)} title={label}>
        <Icon aria-hidden="true" /><span>{label}</span>
      </Link>
    );
  }

  return (
    <div className={styles.shell} data-collapsed={collapsed} data-light-palette={usesLightPalette(pathname) || undefined} data-mobile-open={mobileOpen}>
      <a className={styles.skip} href="#studio-main">К содержимому</a>
      <header className={styles.header}>
        <div className={styles.headerStart}>
          <button aria-controls="studio-sidebar" aria-expanded={!collapsed}
            aria-label={collapsed ? "Развернуть меню" : "Свернуть меню"}
            className={`${styles.iconButton} ${styles.desktopToggle}`} onClick={() => setCollapsed(!collapsed)} type="button">
            {collapsed ? <PanelLeftOpen aria-hidden="true" /> : <PanelLeftClose aria-hidden="true" />}
          </button>
          <button aria-controls="studio-sidebar" aria-expanded={mobileOpen} aria-label="Меню Studio"
            className={`${styles.iconButton} ${styles.mobileToggle}`} onClick={() => setMobileOpen(!mobileOpen)} type="button">
            <Menu aria-hidden="true" />
          </button>
          <Link aria-label="Veyra Studio" className={styles.brand} href="/studio">
            <AudioLines aria-hidden="true" /><span>Veyra <strong>Studio</strong></span>
          </Link>
        </div>
        <div className={styles.headerActions}>
          {channel.data && <Link aria-label="Создать видео" className={styles.create} href="/studio/content/upload">
            <CloudUpload aria-hidden="true" /><span>Создать</span>
          </Link>}
          <div className={styles.themeControl}>
            <button aria-label="Переключить тему оформления" className={styles.iconButton}
              disabled={appearance.disabled}
              onClick={() => appearance.choose(appearance.theme === "dark" ? "light" : "dark")}
              title={appearance.theme === "dark" ? "Текущая тема: тёмная" : "Текущая тема: светлая"}
              type="button">
              {appearance.theme === "dark" ? <Sun aria-hidden="true" /> : <Moon aria-hidden="true" />}
            </button>
            {appearance.isError && <p className={styles.themeError} role="alert">Тема не сохранена</p>}
          </div>
          <Link aria-label="Вернуться в Veyra" className={styles.iconButton} href="/" title="Вернуться в Veyra">
            <ArrowUpRight aria-hidden="true" />
          </Link>
          {user && <StudioUser user={user} />}
        </div>
      </header>

      <aside className={styles.sidebar} id="studio-sidebar">
        {user && channel.data && <StudioIdentity channel={channel.data} user={user} />}
        <nav aria-label="Навигация Studio" className={styles.navigation}>{navigation.slice(0, -1).map(navLink)}</nav>
        <nav aria-label="Дополнительные действия Studio" className={styles.sidebarFooter}>
          {navLink(navigation[4])}
          <a aria-label="Отправить отзыв" className={styles.navLink} href="https://github.com/Maxim-Coder-arch/veyra/issues/new" title="Отправить отзыв на GitHub">
            <MessageSquarePlus aria-hidden="true" /><span>Отправить отзыв</span>
          </a>
          <Link aria-label="Вернуться в Veyra" className={styles.navLink} href="/" title="Вернуться в Veyra">
            <ArrowUpRight aria-hidden="true" /><span>Вернуться в Veyra</span>
          </Link>
        </nav>
      </aside>

      <motion.main animate={{ opacity: 1, y: 0 }} className={styles.main} id="studio-main"
        initial={reducedMotion ? false : { opacity: 0, y: motionOffset.xs }} key={pathname}
        tabIndex={-1} transition={{ duration: reducedMotion ? 0 : motionDuration.fast, ease: motionEase.out }}>
        {appearance.loading || (user && channel.isPending) ? <WorkspaceLoading label="Загрузка Studio" /> :
          !user ? (
            <section className={workspace.panel}><h1>Войдите в Veyra Studio</h1>
              <p className={workspace.muted}>Управление каналом и видео доступно после входа в аккаунт.</p>
              <div><Link className={workspace.primary} href="/auth/login">Войти в Veyra</Link></div>
            </section>
          ) : !channel.data ? (
            channel.error instanceof ApiError && channel.error.status === 404
              ? <section className={workspace.panel}><h1>Канал пока недоступен</h1><Link href="/">Вернуться в Veyra</Link></section>
              : <WorkspaceError error={channel.error} onRetry={() => void channel.refetch()} />
          ) : children}
      </motion.main>
    </div>
  );
}
