"use client";

import { AnimatePresence, motion } from "framer-motion";
import { CircleAlert, LoaderCircle, Play, RotateCcw } from "lucide-react";
import { useCallback, useEffect, useRef, useState, type MouseEvent } from "react";

import { motionDuration } from "@/shared/config/motion";
import { useAppReducedMotion } from "@/shared/model/appearance/use-app-reduced-motion";

import { acceptsPlayerShortcut, playerShortcut } from "../model/shortcuts";
import type { VideoPlayerProps } from "../model/types";
import { useDisplayModes } from "../model/use-display-modes";
import { useVideoPlayback } from "../model/use-video-playback";
import { PlayerControls } from "./player-controls";
import { PlayerMenu, type PlayerMenuAnchor } from "./player-menu";
import { SeekOverlay, type SeekFeedback } from "./seek-overlay";
import styles from "./video-player.module.scss";

const CONTROLS_IDLE_MS = 3000;
const CLICK_DELAY_MS = 500;
const SEEK_FEEDBACK_MS = 700;

export function VideoPlayer(props: VideoPlayerProps) {
  const { source, title, poster, loading, error, onRetry, mini = false, link, miniControls } = props;
  const playback = useVideoPlayback(props);
  const reduced = useAppReducedMotion();
  const containerRef = useRef<HTMLDivElement>(null);
  const modes = useDisplayModes(containerRef, playback.videoRef, mini);
  const idleTimer = useRef<number | undefined>(undefined);
  const seekFeedbackTimer = useRef<number | undefined>(undefined);
  const [seekFeedback, setSeekFeedback] = useState<SeekFeedback | null>(null);
  const clickTimer = useRef<number | undefined>(undefined);
  const dismissWithVideoClick = useRef(false);
  const menuOpener = useRef<HTMLElement | null>(null);
  const [controlsVisible, setControlsVisible] = useState(true);
  const [focusPinned, setFocusPinned] = useState(false);
  const [menu, setMenu] = useState<PlayerMenuAnchor | null>(null);
  const [notice, setNotice] = useState("");
  const [manualLink, setManualLink] = useState("");

  const problem = error ?? playback.error;
  const busy = loading || (playback.buffering && !playback.paused);
  const disabled = !source || Boolean(loading || problem);
  const showControls = controlsVisible || focusPinned || playback.paused || Boolean(menu || manualLink || problem);

  const revealControls = useCallback(() => {
    window.clearTimeout(idleTimer.current);
    setControlsVisible(true);
    idleTimer.current = window.setTimeout(() => setControlsVisible(false), CONTROLS_IDLE_MS);
  }, []);

  useEffect(() => {
    if (!playback.paused) revealControls();
    return () => window.clearTimeout(idleTimer.current);
  }, [playback.paused, revealControls]);

  useEffect(() => {
    setMenu(null);
    setManualLink("");
    setNotice("");
    setFocusPinned(false);
    setSeekFeedback(null);
    revealControls();
    return () => {
      window.clearTimeout(clickTimer.current);
      window.clearTimeout(seekFeedbackTimer.current);
    };
  }, [mini, source?.src, revealControls]);

  useEffect(() => {
    if (!notice) return;
    const timer = window.setTimeout(() => setNotice(""), CONTROLS_IDLE_MS);
    return () => window.clearTimeout(timer);
  }, [notice]);

  const closeMenu = useCallback(() => {
    setMenu(null);
    if (menuOpener.current?.isConnected) menuOpener.current.focus({ preventScroll: true });
    else containerRef.current?.focus({ preventScroll: true });
    menuOpener.current = null;
    revealControls();
  }, [revealControls]);

  function seekBy(step: number) {
    const video = playback.videoRef.current;
    if (!video) return;

    const amount = Math.round(playback.seek(video.currentTime + step) * 10) / 10;
    if (mini || !amount) return;

    setSeekFeedback((previous) => ({
      amount: previous && Math.sign(previous.amount) === Math.sign(amount)
        ? Math.round((previous.amount + amount) * 10) / 10
        : amount,
      sequence: (previous?.sequence ?? 0) + 1,
    }));
    window.clearTimeout(seekFeedbackTimer.current);
    seekFeedbackTimer.current = window.setTimeout(() => setSeekFeedback(null), SEEK_FEEDBACK_MS);
  }

  const shortcutHandler = useRef<(event: KeyboardEvent) => void>(() => undefined);
  useEffect(() => {
    shortcutHandler.current = (event) => {
      if (menu || manualLink) {
        if (event.key === "Escape") {
          event.preventDefault();
          if (menu) closeMenu();
          else setManualLink("");
        }
        return;
      }
      const inside = event.target instanceof Node && Boolean(containerRef.current?.contains(event.target));
      if (!acceptsPlayerShortcut(event, mini, inside)) return;
      const shortcut = playerShortcut(event.code || (event.key === " " ? "Space" : event.key));
      if (!shortcut || (disabled && shortcut.action !== "fullscreen" && shortcut.action !== "escape")) return;
      if (shortcut.action === "escape" && !modes.fullscreen) return;
      if (shortcut.action === "fullscreen" && (!modes.canFullscreen || mini)) return;
      if (event.repeat && ["play", "mute", "fullscreen", "escape"].includes(shortcut.action)) return;

      event.preventDefault();
      revealControls();
      const video = playback.videoRef.current;
      switch (shortcut.action) {
        case "play": void playback.togglePlayback(); break;
        case "mute": playback.toggleMuted(); break;
        case "fullscreen":
        case "escape": void modes.toggleFullscreen(); break;
        case "seekBy": seekBy(shortcut.value); break;
        case "seekRatio": if (video) playback.seek(video.duration * shortcut.value); break;
        case "volumeBy": if (video) playback.changeVolume((video.muted ? 0 : video.volume) + shortcut.value); break;
      }
    };
  });

  useEffect(() => {
    const onKey = (event: KeyboardEvent) => shortcutHandler.current(event);
    document.addEventListener("keydown", onKey);
    return () => document.removeEventListener("keydown", onKey);
  }, []);

  function settings(event: MouseEvent<HTMLButtonElement>) {
    if (menu?.kind === "settings") {
      closeMenu();
      return;
    }
    const bounds = containerRef.current?.getBoundingClientRect();
    if (!bounds) return;
    const button = event.currentTarget.getBoundingClientRect();
    menuOpener.current = event.currentTarget;
    setMenu({
      kind: "settings",
      includePlaybackActions: window.matchMedia("(hover: none)").matches,
      x: button.right - bounds.left,
      y: button.top - bounds.top,
    });
    revealControls();
  }

  function context(event: MouseEvent<HTMLDivElement>) {
    if (event.target instanceof Element && event.target.closest("input, [role=menu]")) return;
    event.preventDefault();
    if (disabled) return;
    const bounds = event.currentTarget.getBoundingClientRect();
    menuOpener.current = null;
    setMenu({ kind: "context", x: event.clientX - bounds.left, y: event.clientY - bounds.top });
    revealControls();
  }

  async function copyLink() {
    const url = new URL(link ?? window.location.pathname, window.location.origin).href;
    try {
      await navigator.clipboard.writeText(url);
      setNotice("Ссылка скопирована");
    } catch {
      setManualLink(url);
    }
  }

  function clickVideo(event: MouseEvent<HTMLVideoElement>) {
    if (dismissWithVideoClick.current) {
      dismissWithVideoClick.current = false;
      return;
    }
    const touch = ("pointerType" in event.nativeEvent && event.nativeEvent.pointerType === "touch") ||
      window.matchMedia("(hover: none)").matches;
    if (touch && !showControls) {
      revealControls();
      return;
    }
    revealControls();
    if (disabled) return;
    window.clearTimeout(clickTimer.current);
    if (event.detail > 1) return;
    if (touch || mini) void playback.togglePlayback();
    else clickTimer.current = window.setTimeout(() => void playback.togglePlayback(), CLICK_DELAY_MS);
  }

  return (
    <div aria-label={`Видеоплеер — ${title}`} className={styles.player}
      data-controls={showControls} data-mini={mini || undefined} data-reduced-motion={reduced}
      id="active-video-player" onContextMenu={context}
      onFocusCapture={(event) => { if (event.target.matches(":focus-visible")) setFocusPinned(true); }}
      onBlurCapture={(event) => {
        if (!event.relatedTarget || !event.currentTarget.contains(event.relatedTarget)) setFocusPinned(false);
      }}
      onPointerMove={(event) => { if (event.pointerType === "mouse") revealControls(); }}
      onPointerDownCapture={(event) => {
        dismissWithVideoClick.current = Boolean(menu && event.target === playback.videoRef.current);
        revealControls();
      }} ref={containerRef} role="group" tabIndex={0}>
      <video aria-label={title} className={styles.video} playsInline poster={poster ?? undefined} preload="metadata"
        onClick={clickVideo} onDoubleClick={() => {
          window.clearTimeout(clickTimer.current);
          if (!mini) void modes.toggleFullscreen();
        }} ref={playback.videoRef} />

      <AnimatePresence initial={false} onExitComplete={() => {
        if (!containerRef.current?.contains(document.activeElement)) setFocusPinned(false);
      }}>
        {!loading && problem ? (
          <motion.div key="error" className={styles.message} animate={{ opacity: 1 }} exit={{ opacity: 0 }}
            initial={{ opacity: 0 }} transition={{ duration: reduced ? 0 : motionDuration.fast }}>
            <CircleAlert aria-hidden="true" />
            <p role="alert">{problem}</p>
            {(source || onRetry) && <button className={styles.glassButton} onClick={onRetry ?? playback.retry} type="button">
              <RotateCcw aria-hidden="true" /> Повторить
            </button>}
          </motion.div>
        ) : busy ? (
          <div className={styles.message} key="buffering" role="status">
            <LoaderCircle aria-hidden="true" className={styles.spinner} />
            <span>{loading ? "Подключаем видео…" : "Буферизация…"}</span>
          </div>
        ) : playback.paused && source ? (
          <motion.button aria-label={playback.ended ? "Смотреть снова" : "Начать воспроизведение"}
            className={`${styles.glassButton} ${styles.centerPlay}`} key="play"
            animate={{ opacity: 1 }} exit={{ opacity: 0, pointerEvents: "none" }} initial={{ opacity: 0 }}
            onClick={playback.togglePlayback} transition={{ duration: reduced ? 0 : motionDuration.fast }} type="button">
            {playback.ended ? <RotateCcw aria-hidden="true" /> : <Play aria-hidden="true" />}
          </motion.button>
        ) : null}
      </AnimatePresence>

      {!mini && <SeekOverlay feedback={seekFeedback} onSeek={seekBy} reduced={reduced}
        visible={showControls && !disabled && playback.seekable && !menu} />}
      {(source || loading) && <PlayerControls disabled={disabled} hidden={!showControls} mini={mini}
        modes={modes} onSettings={settings} playback={playback} settingsOpen={Boolean(menu)} />}
      {miniControls}
      <AnimatePresence>
        {menu && <PlayerMenu key={`${menu.kind}:${menu.x}:${menu.y}`} anchor={menu} close={closeMenu}
          container={containerRef} copy={() => void copyLink()} mini={mini} modes={modes} playback={playback} reduced={reduced} />}
      </AnimatePresence>
      {(notice || modes.error) && <p className={styles.notice} role="status">{notice || modes.error}</p>}
      {manualLink && <div className={styles.copy}>
        <input aria-label="Ссылка на видео" onFocus={(event) => event.currentTarget.select()} readOnly value={manualLink}
          onKeyDown={(event) => { if (event.key === "Escape") setManualLink(""); }} />
        <button className={styles.glassButton} onClick={() => setManualLink("")} type="button">Готово</button>
      </div>}
    </div>
  );
}
