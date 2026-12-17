"use client";

import Link from "next/link";

import { Bell, Download, X } from "lucide-react";

import { useEffect, useRef, useState } from "react";

import { useCurrentUser } from "@/shared/model/auth";

import { AccountPopover } from "./account-popover";

import styles from "../../styles/app-header.module.scss";

export const HeaderActions = () => {
    const { data: user, isPending } = useCurrentUser();
    const showNotifications = process.env.NODE_ENV === "development" || Boolean(user);
    const [notificationsOpen, setNotificationsOpen] = useState(false);
    const rootRef = useRef<HTMLDivElement>(null);
    const triggerRef = useRef<HTMLButtonElement>(null);

    useEffect(() => {
        if (!notificationsOpen) return;

        function handlePointerDown(event: PointerEvent) { if (!rootRef.current?.contains(event.target as Node)) { setNotificationsOpen(false); } }

        document.addEventListener("pointerdown", handlePointerDown);

        return () => { document.removeEventListener("pointerdown", handlePointerDown); }; }, [notificationsOpen]);

    function closeNotifications() {
        setNotificationsOpen(false);
        triggerRef.current?.focus();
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

        {user && (/* showNotifications */
            <div
                className={styles["notificationWrap"]}
                onKeyDown={(event) => {
                    if (event.key !== "Escape" || !notificationsOpen) return;

                    event.preventDefault();
                    closeNotifications();
                }}
                ref={rootRef}
            >
                <button
                    aria-controls="notifications"
                    aria-expanded={notificationsOpen}
                    aria-haspopup="dialog"
                    aria-label="Уведомления"
                    className={styles["actionIcon"]}
                    onClick={() => setNotificationsOpen((open) => !open)}
                    ref={triggerRef}
                    type="button"
                >
                    <Bell aria-hidden="true" />
                </button>

                <div
                    aria-hidden={!notificationsOpen}
                    aria-labelledby="notifications-title"
                    className={styles["notificationPanel"]}
                    data-open={notificationsOpen}
                    id="notifications"
                    role="dialog"
                >
                    <div className={styles["notificationPanelHeader"]}>
                        <h2
                            className={styles["notificationPanelTitle"]}
                            id="notifications-title"
                        >
                            Уведомления
                        </h2>

                        <button
                            aria-label="Закрыть"
                            className={styles["notificationPanelClose"]}
                            onClick={closeNotifications}
                            type="button"
                        >
                            <X aria-hidden="true" />
                        </button>
                    </div>

                    <div className={styles["notificationPanelBody"]} />
                </div>
            </div>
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