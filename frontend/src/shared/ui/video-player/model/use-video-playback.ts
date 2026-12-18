"use client";

import { useEffect, useRef, useState } from "react";

import { connectHls } from "./hls-source";
import type { Quality, StreamFailure, VideoPlayerProps } from "./types";

export function useVideoPlayback({
  source,
  continuityKey,
  autoPlay = false,
  initialMuted = false,
  onStreamFailure,
  onPlayingChange,
}: VideoPlayerProps) {
  const videoRef = useRef<HTMLVideoElement>(null);
  const lastMedia = useRef<string | undefined>(undefined);
  const preferMediaSource = useRef(false);
  const engine = useRef<ReturnType<typeof connectHls> | null>(null);
  const playbackIntent = useRef(autoPlay);
  const resumeTime = useRef(0);
  const restore = useRef(false);
  const qualityRef = useRef(-1);
  const failureHandler = useRef(onStreamFailure);
  const playingHandler = useRef(onPlayingChange);
  const [attempt, setAttempt] = useState(0);
  const [time, setTime] = useState(0);
  const [duration, setDuration] = useState(0);
  const [volume, setVolume] = useState(1);
  const [muted, setMuted] = useState(initialMuted);
  const [paused, setPaused] = useState(true);
  const [buffering, setBuffering] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [qualities, setQualities] = useState<Quality[]>([]);
  const [quality, setQuality] = useState(-1);
  const src = source?.src;
  const expiresAt = source?.expiresAt;
  const mediaKey = continuityKey ?? src;

  useEffect(() => { failureHandler.current = onStreamFailure; }, [onStreamFailure]);
  useEffect(() => { playingHandler.current = onPlayingChange; }, [onPlayingChange]);

  useEffect(() => {
    const video = videoRef.current;
    if (!video) return;
    video.muted = initialMuted;
  }, [initialMuted]);

  useEffect(() => {
    const video = videoRef.current;
    if (!video || !src) return;

    if (lastMedia.current !== mediaKey) {
      lastMedia.current = mediaKey;
      preferMediaSource.current = false;
      playbackIntent.current = autoPlay;
      resumeTime.current = 0;
      qualityRef.current = -1;
      setQuality(-1);
      setTime(0);
      setDuration(0);
    }

    let failed = false;
    let expirationTimer: number | undefined;

    function clearExpiration() {
      window.clearTimeout(expirationTimer);
    }

    function fail(reason: StreamFailure) {
      if (failed) return;
      failed = true;
      clearExpiration();
      video?.pause();
      setBuffering(false);

      const expired = expiresAt !== undefined && Date.now() >= expiresAt;
      if (failureHandler.current?.(expired ? "expired" : reason)) {
        setBuffering(true);
        return;
      }

      const messages = {
        expired: "Сессия воспроизведения истекла.",
        "segment-forbidden": "Видеопоток больше недоступен. Попробуйте подключиться снова.",
        "native-network": "Не удалось загрузить видеопоток.",
        unavailable: "Видео сейчас недоступно для воспроизведения.",
        unsupported: "Этот браузер не поддерживает воспроизведение HLS.",
        playback: "Не удалось воспроизвести видео.",
      };
      setError(messages[expired ? "expired" : reason]);
    }

    function watchExpiration() {
      clearExpiration();
      if (expiresAt === undefined) return;
      expirationTimer = window.setTimeout(
        () => fail("expired"),
        Math.min(Math.max(0, expiresAt - Date.now()), 2_147_483_647),
      );
    }

    function rememberTime() {
      if (!video || restore.current) return;
      resumeTime.current = video.currentTime;
      setTime(video.currentTime);
    }

    function beginRestore() {
      rememberTime();
      restore.current = true;
      setBuffering(true);
    }

    function updateDuration() {
      if (video) setDuration(Number.isFinite(video.duration) ? video.duration : 0);
    }

    function updateVolume() {
      if (!video) return;
      setVolume(video.volume);
      setMuted(video.muted);
    }

    function onMetadata() {
      if (!video) return;
      updateDuration();
      if (restore.current) {
        const limit = Number.isFinite(video.duration) ? video.duration : resumeTime.current;
        video.currentTime = Math.min(resumeTime.current, limit);
        restore.current = false;
      }

      if (playbackIntent.current) {
        void video.play().catch(() => { setPaused(true); });
      }
    }

    const events = {
      loadedmetadata: onMetadata,
      durationchange: updateDuration,
      timeupdate: rememberTime,
      volumechange: updateVolume,
      waiting: () => { if (!failed) setBuffering(true); },
      seeking: () => {
        if (expiresAt !== undefined && Date.now() >= expiresAt) fail("expired");
        else if (!failed) setBuffering(true);
      },
      seeked: () => { if (!failed) setBuffering(false); },
      canplay: () => { if (!failed) setBuffering(false); },
      playing: () => {
        if (failed) return;
        setBuffering(false);
        setPaused(false);
        playingHandler.current?.(true);
        watchExpiration();
      },
      play: () => {
        setPaused(false);
        watchExpiration();
      },
      pause: () => {
        clearExpiration();
        setPaused(true);
        playingHandler.current?.(false);
      },
      ended: () => {
        clearExpiration();
        playbackIntent.current = false;
        playingHandler.current?.(false);
      },
    };

    for (const [event, listener] of Object.entries(events)) {
      video.addEventListener(event, listener);
    }
    updateVolume();
    setError(null);
    setQualities([]);
    setBuffering(true);
    restore.current = true;
    const stream = connectHls(video, src, qualityRef.current, preferMediaSource.current, {
      onQualities: (available) => {
        setQualities(available);
        if (!available.some(({ height }) => height === qualityRef.current)) {
          qualityRef.current = -1;
          setQuality(-1);
        }
      },
      onFailure: fail,
      onSourceChange: beginRestore,
      onMediaSource: () => { preferMediaSource.current = true; },
      getStartTime: () => resumeTime.current,
    });
    engine.current = stream;

    return () => {
      clearExpiration();
      rememberTime();
      playingHandler.current?.(false);
      for (const [event, listener] of Object.entries(events)) {
        video.removeEventListener(event, listener);
      }
      stream.destroy();
      engine.current = null;
      video.removeAttribute("src");
      video.load();
    };
  }, [src, expiresAt, attempt, mediaKey, autoPlay]);

  async function togglePlayback() {
    const video = videoRef.current;
    if (!video || !src) return;
    playbackIntent.current = video.paused;

    if (!video.paused) {
      video.pause();
      return;
    }

    try {
      await video.play();
    } catch (reason) {
      if (reason instanceof DOMException && reason.name === "NotAllowedError") {
        setError("Браузер заблокировал воспроизведение.");
        setBuffering(false);
      }
    }
  }

  function seek(target: number) {
    if (videoRef.current && duration > 0) videoRef.current.currentTime = target;
  }

  function changeVolume(value: number) {
    const video = videoRef.current;
    if (!video) return;
    video.volume = value;
    video.muted = value === 0;
  }

  function toggleMuted() {
    const video = videoRef.current;
    if (!video) return;
    if (video.volume === 0) video.volume = 1;
    video.muted = !video.muted;
  }

  function selectQuality(height: number) {
    qualityRef.current = height;
    setQuality(height);
    engine.current?.selectQuality(height);
  }

  return {
    videoRef, time, duration, volume, muted, paused, buffering, error, qualities, quality,
    togglePlayback, seek, changeVolume, toggleMuted, selectQuality,
    retry: () => setAttempt((value) => value + 1),
  };
}
