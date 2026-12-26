"use client";

import Form from "next/form";

import { Mic, Search, SlidersHorizontal, X } from "lucide-react";
import { useEffect, useRef, useState } from "react";

import styles from "../../styles/app-header.module.scss";

export const HeaderSearch = () => {
    const [settingsOpen, setSettingsOpen] = useState(false);
    const rootRef = useRef<HTMLDivElement>(null);
    const triggerRef = useRef<HTMLButtonElement>(null);

    useEffect(() => {
        if (!settingsOpen) return;

        function handlePointerDown(event: PointerEvent) {
            if (!rootRef.current?.contains(event.target as Node)) {
                setSettingsOpen(false);
            }
        }

        document.addEventListener("pointerdown", handlePointerDown);

        return () => {
            document.removeEventListener("pointerdown", handlePointerDown);
        };
    }, [settingsOpen]);

    function closeSettings() {
        setSettingsOpen(false);
        triggerRef.current?.focus();
    }

    return (
        <div
            className={styles["searchWrap"]}
            onKeyDown={(event) => {
                if (event.key !== "Escape" || !settingsOpen) return;

                event.preventDefault();
                closeSettings();
            }}
            ref={rootRef}
        >
            <Form
                action="/search"
                className={styles["search"]}
                data-route-search=""
                onSubmit={() => setSettingsOpen(false)}
                role="search"
            >
                <input
                    aria-label="Поиск видео"
                    name="q"
                    placeholder="Что хочешь посмотреть?"
                    type="search"
                />

                <button aria-label="Найти" className={styles.searchSubmit} type="submit">
                    <Search aria-hidden="true" />
                </button>
            </Form>

            <span aria-hidden="true" className={styles.searchMic}><Mic /></span>

            <button
                aria-controls="search-settings"
                aria-expanded={settingsOpen}
                aria-haspopup="dialog"
                aria-label="Параметры поиска"
                className={styles.searchSettings}
                onClick={() => setSettingsOpen((open) => !open)}
                ref={triggerRef}
                type="button"
            >
                <SlidersHorizontal aria-hidden="true" />
            </button>

            <div
                aria-hidden={!settingsOpen}
                aria-labelledby="search-settings-title"
                className={styles["searchPanel"]}
                data-open={settingsOpen}
                id="search-settings"
                role="dialog"
            >
                <div className={styles["searchPanelHeader"]}>
                    <h2
                        className={styles["searchPanelTitle"]}
                        id="search-settings-title"
                    >
                        Параметры поиска
                    </h2>

                    <button
                        aria-label="Закрыть"
                        className={styles["searchPanelClose"]}
                        onClick={closeSettings}
                        type="button"
                    >
                        <X aria-hidden="true" />
                    </button>
                </div>

                <div className={styles["searchPanelBody"]} />
            </div>
        </div>
    );
};