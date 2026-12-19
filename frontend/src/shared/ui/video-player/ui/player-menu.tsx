import { AnimatePresence, motion } from "framer-motion";
import { Check, ChevronLeft, ChevronRight } from "lucide-react";
import { useEffect, useLayoutEffect, useRef, useState, type KeyboardEvent, type RefObject } from "react";

import { motionDuration } from "@/shared/config/motion";

import type { useDisplayModes } from "../model/use-display-modes";
import type { useVideoPlayback } from "../model/use-video-playback";
import styles from "./video-player.module.scss";

export interface PlayerMenuAnchor {
  kind: "settings" | "context";
  includePlaybackActions?: boolean;
  x: number;
  y: number;
}

const rates = [0.25, 0.5, 0.75, 1, 1.25, 1.5, 1.75, 2];
type MenuSection = "quality" | "rate";

function focusButtons(panel: Element | null) {
  return Array.from(panel?.querySelectorAll<HTMLButtonElement>("button:not(:disabled)") ?? []);
}

export function PlayerMenu({ anchor, container, playback, modes, close, copy, reduced, mini }: {
  anchor: PlayerMenuAnchor;
  container: RefObject<HTMLDivElement | null>;
  playback: ReturnType<typeof useVideoPlayback>;
  modes: ReturnType<typeof useDisplayModes>;
  close: () => void;
  copy: () => void;
  reduced: boolean;
  mini: boolean;
}) {
  const mainRef = useRef<HTMLDivElement>(null);
  const subRef = useRef<HTMLDivElement>(null);
  const menuRef = useRef<HTMLDivElement>(null);
  const opener = useRef<HTMLButtonElement | null>(null);
  const [section, setSection] = useState<MenuSection | null>(null);
  const transition = { duration: reduced ? 0 : motionDuration.fast };

  useLayoutEffect(() => {
    const base = container.current;
    const main = mainRef.current;
    if (!base || !main) return;

    function position() {
      if (!base || !main) return;
      const bounds = base.getBoundingClientRect();
      const left = Math.max(0, -bounds.left);
      const top = Math.max(0, -bounds.top);
      const width = Math.max(0, Math.min(bounds.right, window.innerWidth) - Math.max(0, bounds.left));
      const height = Math.max(0, Math.min(bounds.bottom, window.innerHeight) - Math.max(0, bounds.top));
      const right = left + width;
      const bottom = top + height;
      const fit = (value: number, min: number, max: number) => Math.min(Math.max(value, min), Math.max(min, max));

      main.style.maxWidth = `${width}px`;
      main.style.maxHeight = `${height}px`;
      const x = fit(anchor.kind === "settings" ? anchor.x - main.offsetWidth : anchor.x, left, right - main.offsetWidth);
      const y = fit(anchor.kind === "settings" ? anchor.y - main.offsetHeight : anchor.y, top, bottom - main.offsetHeight);
      main.style.left = `${x}px`;
      main.style.top = `${y}px`;

      const sub = subRef.current;
      if (!sub) return;
      sub.style.maxWidth = `${width}px`;
      sub.style.maxHeight = `${height}px`;
      const adjacent = right - x - main.offsetWidth >= sub.offsetWidth
        ? x + main.offsetWidth
        : x - left >= sub.offsetWidth ? x - sub.offsetWidth : x;
      sub.style.left = `${fit(adjacent, left, right - sub.offsetWidth)}px`;
      sub.style.top = `${fit(y, top, bottom - sub.offsetHeight)}px`;
    }

    position();
    const observer = new ResizeObserver(position);
    observer.observe(base);
    window.addEventListener("scroll", position, { passive: true, capture: true });
    return () => {
      observer.disconnect();
      window.removeEventListener("scroll", position, true);
    };
  }, [anchor, container, section]);

  useLayoutEffect(() => {
    focusButtons(section ? subRef.current : mainRef.current)[0]?.focus({ preventScroll: true });
  }, [section]);

  useEffect(() => {
    const outside = (event: PointerEvent) => {
      if (event.target instanceof Node && !menuRef.current?.contains(event.target) &&
          !(event.target instanceof Element && event.target.closest("[aria-haspopup=menu]"))) close();
    };
    document.addEventListener("pointerdown", outside);
    return () => document.removeEventListener("pointerdown", outside);
  }, [close]);

  function open(next: MenuSection, button: HTMLButtonElement) {
    opener.current = button;
    setSection(next);
  }

  function run(action: () => void) {
    action();
    close();
  }

  function handleKeys(event: KeyboardEvent<HTMLDivElement>) {
    if (event.key === "Escape") {
      event.preventDefault();
      event.stopPropagation();
      close();
      return;
    }
    if (event.key === "Tab") {
      close();
      return;
    }
    if (event.key === "ArrowLeft" && section) {
      event.preventDefault();
      setSection(null);
      requestAnimationFrame(() => opener.current?.focus({ preventScroll: true }));
      return;
    }
    if (event.key === "ArrowRight" && event.target instanceof HTMLButtonElement &&
        event.target.getAttribute("aria-haspopup") === "menu") {
      event.preventDefault();
      event.target.click();
      return;
    }

    if (!["ArrowDown", "ArrowUp", "Home", "End"].includes(event.key)) return;
    event.preventDefault();
    const buttons = focusButtons(event.target instanceof Element ? event.target.closest("[role=menu]") : null);
    if (!buttons.length) return;
    const current = buttons.findIndex((button) => button === document.activeElement);
    const next = event.key === "Home" ? 0 : event.key === "End" ? buttons.length - 1
      : (current + (event.key === "ArrowDown" ? 1 : -1) + buttons.length) % buttons.length;
    buttons[next]?.focus({ preventScroll: true });
  }

  const context = anchor.kind === "context";
  const includePlaybackActions = context || anchor.includePlaybackActions;
  return (
    <div onKeyDown={handleKeys} ref={menuRef}>
      <motion.div aria-label={context ? "Действия с видео" : "Настройки плеера"} className={styles.menu} ref={mainRef}
        animate={{ opacity: 1 }} exit={{ opacity: 0 }} initial={{ opacity: 0 }} role="menu" transition={transition}>
        {includePlaybackActions && <>
          <button onClick={() => run(() => void playback.togglePlayback())} role="menuitem" type="button">
            {playback.paused ? "Продолжить" : "Пауза"}
          </button>
          <button onClick={() => run(playback.toggleMuted)} role="menuitem" type="button">
            {playback.muted ? "Включить звук" : "Выключить звук"}
          </button>
          <div className={styles.menuDivider} role="separator" />
        </>}
        <button aria-expanded={section === "rate"} aria-haspopup="menu" onClick={(event) => open("rate", event.currentTarget)}
          role="menuitem" type="button">Скорость <span>{playback.rate}×</span><ChevronRight aria-hidden="true" /></button>
        <button aria-expanded={section === "quality"} aria-haspopup="menu" onClick={(event) => open("quality", event.currentTarget)}
          role="menuitem" type="button">Качество <span>{playback.quality < 0 ? "Авто" : `${playback.quality}p`}</span><ChevronRight aria-hidden="true" /></button>
        {includePlaybackActions && <>
          <div className={styles.menuDivider} role="separator" />
          <button disabled={!modes.canPip || mini} onClick={() => run(() => void modes.togglePip())} role="menuitem" type="button">
            {modes.pip ? "Закрыть картинку в картинке" : "Картинка в картинке"}
          </button>
          <button disabled={!modes.canFullscreen || mini} onClick={() => run(() => void modes.toggleFullscreen())} role="menuitem" type="button">
            {modes.fullscreen ? "Выйти из полноэкранного режима" : "Полный экран"}
          </button>
          <div className={styles.menuDivider} role="separator" />
          <button onClick={() => run(copy)} role="menuitem" type="button">Копировать ссылку на видео</button>
        </>}
      </motion.div>
      <AnimatePresence>
        {section && <motion.div aria-label={section === "rate" ? "Скорость" : "Качество"} className={`${styles.menu} ${styles.submenu}`}
          ref={subRef} animate={{ opacity: 1 }} exit={{ opacity: 0 }} initial={{ opacity: 0 }} role="menu" transition={transition}>
          <button onClick={() => {
            setSection(null);
            requestAnimationFrame(() => opener.current?.focus({ preventScroll: true }));
          }} role="menuitem" type="button"><ChevronLeft aria-hidden="true" /> {section === "rate" ? "Скорость" : "Качество"}</button>
          <div className={styles.menuDivider} role="separator" />
          {(section === "rate" ? rates : [-1, ...playback.qualities.map(({ height }) => height)]).map((value) => {
            const active = value === (section === "rate" ? playback.rate : playback.quality);
            return (
              <button aria-checked={active} key={value} onClick={() => run(() =>
                section === "rate" ? playback.changeRate(value) : playback.selectQuality(value))}
                role="menuitemradio" type="button">
                {section === "rate" ? `${value}×` : value < 0 ? "Авто" : `${value}p`}
                {active && <Check aria-hidden="true" />}
              </button>
            );
          })}
        </motion.div>}
      </AnimatePresence>
    </div>
  );
}
