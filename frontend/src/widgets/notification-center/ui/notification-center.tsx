"use client";

import { useQuery } from "@tanstack/react-query";
import { AnimatePresence } from "framer-motion";
import { Bell } from "lucide-react";
import { usePathname, useRouter } from "next/navigation";
import { useEffect, useId, useRef, useState } from "react";

import { unreadNotificationsOptions } from "@/entities/notification";

import { NotificationInbox } from "./notification-inbox";
import styles from "./notification-center.module.scss";

export function NotificationCenter({ viewerId, triggerClassName }: { viewerId: string; triggerClassName: string }) {
  const { data: unread } = useQuery(unreadNotificationsOptions(viewerId));
  const [open, setOpen] = useState(false);
  const isOpen = useRef(false);
  const root = useRef<HTMLDivElement>(null);
  const trigger = useRef<HTMLButtonElement>(null);
  const id = useId();
  const router = useRouter();
  const pathname = usePathname();

  function close(restoreFocus: boolean) {
    isOpen.current = false;
    setOpen(false);
    if (restoreFocus) trigger.current?.focus();
  }

  useEffect(() => {
    close(false);
  }, [pathname]);

  useEffect(() => {
    if (!open) return;
    function handleOutside(event: PointerEvent) {
      if (event.target instanceof Node && !root.current?.contains(event.target)) close(false);
    }
    document.addEventListener("pointerdown", handleOutside);
    return () => document.removeEventListener("pointerdown", handleOutside);
  }, [open]);

  const count = unread?.count ?? 0;

  return (
    <div className={styles.root} ref={root}
      onBlur={(event) => {
        if (isOpen.current && event.relatedTarget && !event.currentTarget.contains(event.relatedTarget)) close(false);
      }}
      onKeyDown={(event) => {
        if (event.key !== "Escape" || !isOpen.current) return;
        event.preventDefault();
        event.stopPropagation();
        close(true);
      }}>
      <button aria-controls={open ? id : undefined} aria-expanded={open} aria-haspopup="dialog"
        aria-label={count ? `Уведомления, непрочитанных: ${count}` : "Уведомления"}
        className={`${triggerClassName} ${styles.trigger}`}
        onClick={() => {
          if (isOpen.current) {
            close(true);
          } else {
            isOpen.current = true;
            setOpen(true);
          }
        }}
        ref={trigger} type="button">
        <Bell aria-hidden="true" />
        {count > 0 && <span aria-hidden="true" className={styles.badge}>{count > 99 ? "99+" : count}</span>}
      </button>
      <AnimatePresence>
        {open && <NotificationInbox id={id} onClose={() => close(true)} onNavigate={(href) => {
          if (!isOpen.current) return;
          close(true);
          router.push(href);
        }} unreadCount={unread?.count} viewerId={viewerId} />}
      </AnimatePresence>
    </div>
  );
}
