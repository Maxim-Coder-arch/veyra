"use client";

import Form from "next/form";
import { Mic, Search, SlidersHorizontal } from "lucide-react";
import { useEffect, useId, useRef, useState } from "react";

import { effective, parameters, SearchSettings, Suggestions, usePreferences, useSubmit, useSuggestions } from "@/features/search";
import { useCurrentUser } from "@/shared/model/auth";

import styles from "../../styles/app-header.module.scss";

export function HeaderSearch() {
  const { data: user, isPending } = useCurrentUser();
  const viewer = user?.id ?? "guest";
  return <SearchBox key={viewer} viewer={viewer} restoring={isPending} />;
}

function SearchBox({ viewer, restoring }: { viewer: string; restoring: boolean }) {
  const [settingsOpen, setSettingsOpen] = useState(false);
  const [open, setOpen] = useState(false);
  const [text, setText] = useState("");
  const [index, setIndex] = useState(-1);
  const root = useRef<HTMLDivElement>(null);
  const form = useRef<HTMLFormElement>(null);
  const input = useRef<HTMLInputElement>(null);
  const listId = useId();
  const preferences = usePreferences(viewer);
  const ready = preferences.ready && !restoring;
  const search = useSubmit(viewer, preferences.values);
  const expanded = open && ready && !search.busy && !search.error;
  const suggestions = useSuggestions(viewer, text, expanded);
  const active = expanded && suggestions.items[index] ? index : -1;

  function close() {
    setOpen(false);
    setIndex(-1);
  }

  useEffect(() => {
    function outside(event: PointerEvent) {
      if (!root.current?.contains(event.target as Node)) close();
    }
    document.addEventListener("pointerdown", outside);
    return () => document.removeEventListener("pointerdown", outside);
  }, []);

  async function choose(query: string) {
    if (!ready || !query.trim() || search.busy) return;
    setText(query);
    close();
    if (!await search.submit(query) || !form.current) return;

    // Only the confirmed Next form submission should start the global route loader.
    const element = form.current;
    element.dataset.routeSearch = "";
    try {
      element.requestSubmit();
    } finally {
      delete element.dataset.routeSearch;
    }
  }

  return (
    <div className={styles.searchWrap}>
      <div className={styles.searchBox} ref={root}
        onBlur={event => {
          if (!event.currentTarget.contains(event.relatedTarget)) close();
        }}
        onKeyDown={event => {
          if (event.key === "Escape") {
            event.preventDefault();
            input.current?.focus();
            search.cancel();
            close();
          }
        }}>
        <Form action="/search" ref={form} className={styles.search} role="search"
          onSubmit={event => {
            if (event.currentTarget.hasAttribute("data-route-search")) return;
            event.preventDefault();
            void choose(suggestions.items[active]?.query ?? text);
          }}>
          <input ref={input} role="combobox" aria-label="Поиск видео" aria-autocomplete="list"
            aria-expanded={expanded} aria-controls={expanded ? listId : undefined}
            aria-activedescendant={active >= 0 ? listId + active : undefined}
            autoComplete="off" name="q" maxLength={160} type="search" value={text}
            placeholder="Что хочешь посмотреть?"
            onFocus={() => setOpen(true)} onClick={() => setOpen(true)}
            onChange={event => {
              search.cancel();
              setText(event.target.value);
              setIndex(-1);
              setOpen(true);
            }}
            onKeyDown={event => {
              if (event.nativeEvent.isComposing || !["ArrowDown", "ArrowUp"].includes(event.key)) return;
              event.preventDefault();
              setOpen(true);
              const count = suggestions.items.length;
              if (!count) return;
              setIndex(event.key === "ArrowDown" ? (active + 1) % count : active <= 0 ? count - 1 : active - 1);
            }}
          />
          {[...parameters(effective(preferences.values))].map(([name, value]) => (
            <input key={name + value} type="hidden" name={name} value={value} />
          ))}
          <button aria-label="Найти" className={styles.searchSubmit} type="submit"
            disabled={!ready || search.busy || !text.trim()} aria-busy={search.busy}>
            <Search aria-hidden="true" />
          </button>
        </Form>
        {expanded && <Suggestions id={listId} active={active} model={suggestions} choose={choose}
          short={text.trim().length === 1} reset={() => { input.current?.focus(); setIndex(-1); }} />}
        {search.error && <div role="alert" className={styles.searchError}>{search.error}</div>}
      </div>
      <span aria-hidden="true" className={styles.searchMic}><Mic /></span>
      <button aria-expanded={settingsOpen} aria-haspopup="dialog" aria-label="Параметры поиска"
        className={styles.searchSettings} disabled={!ready || search.busy}
        onClick={() => { close(); setSettingsOpen(true); }} type="button">
        <SlidersHorizontal aria-hidden="true" />
      </button>
      <SearchSettings open={settingsOpen} onClose={() => setSettingsOpen(false)}
        values={preferences.values} update={preferences.update} />
    </div>
  );
}
