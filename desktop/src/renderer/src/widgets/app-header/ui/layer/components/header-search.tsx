import { Search, SlidersHorizontal, X } from "lucide-react";
import { useEffect, useRef, useState, type FormEvent } from "react";
import { useLocation, useNavigate } from "react-router-dom";

import styles from "../../styles/app-header.module.scss";

export const HeaderSearch = () => {
  const navigate = useNavigate();
  const { search } = useLocation();
  const query = new URLSearchParams(search).get("q") ?? "";
  const [settingsOpen, setSettingsOpen] = useState(false);
  const rootRef = useRef<HTMLDivElement>(null);
  const triggerRef = useRef<HTMLButtonElement>(null);

  useEffect(() => {
    if (!settingsOpen) return;

    const handlePointerDown = (event: PointerEvent) => {
      if (!rootRef.current?.contains(event.target as Node)) {
        setSettingsOpen(false);
      }
    };

    document.addEventListener("pointerdown", handlePointerDown);

    return () => {
      document.removeEventListener("pointerdown", handlePointerDown);
    };
  }, [settingsOpen]);

  const closeSettings = () => {
    setSettingsOpen(false);
    triggerRef.current?.focus();
  };

  const handleSubmit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();

    const formData = new FormData(event.currentTarget);
    const value = formData.get("q");
    const text = typeof value === "string" ? value.trim() : "";

    navigate(text ? `/search?q=${encodeURIComponent(text)}` : "/search");
  };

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
      <form
        className={styles["search"]}
        data-route-search=""
        onSubmit={handleSubmit}
        role="search"
      >
        <Search aria-hidden="true" className={styles["searchIcon"]} />

        <input
          aria-label="Поиск видео"
          defaultValue={query}
          key={query}
          name="q"
          placeholder="Что хочешь посмотреть?"
          type="search"
        />

        <button
          aria-controls="search-settings"
          aria-expanded={settingsOpen}
          aria-haspopup="dialog"
          aria-label="Параметры поиска"
          onClick={() => setSettingsOpen((open) => !open)}
          ref={triggerRef}
          type="button"
        >
          <SlidersHorizontal aria-hidden="true" />
        </button>
      </form>

      <div
        aria-hidden={!settingsOpen}
        aria-labelledby="search-settings-title"
        className={styles["searchPanel"]}
        data-open={settingsOpen}
        id="search-settings"
        role="dialog"
      >
        <div className={styles["searchPanelHeader"]}>
          <h2 className={styles["searchPanelTitle"]} id="search-settings-title">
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
