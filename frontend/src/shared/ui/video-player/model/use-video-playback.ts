"use client";

import { useEffect, useLayoutEffect, useRef, useState } from "react";

import { connectHls } from "./hls-source";
import type { Quality, StreamFailure, VideoPlayerProps } from "./types";

const audioPreferences = {
  watch: { volume: 1, muted: false, lastAudibleVolume: 1 },
  shorts: { volume: 1, muted: true, lastAudibleVolume: 1 },
};

interface PlaybackOptions extends VideoPlayerProps {
  audioProfile?: keyof typeof audioPreferences;
  startAt?: number;
  onPositionSaved?: (time: number) => void;
}

export function useVideoPlayback({
  source,
  continuityKey,
  autoPlay = false,
  initialMuted,
  mini,
  onActivityChange,
  onStreamFailure,
  onPlayingChange,
  onEnded,
  audioProfile = "watch",
  startAt = 0,
  onPositionSaved,
}: PlaybackOptions) {
  const audioPreference = audioPreferences[audioProfile];
  const videoRef = useRef<HTMLVideoElement>(null);
  const lastMedia = useRef<string | undefined>(undefined);
  const preferMediaSource = useRef(false);
  const engine = useRef<ReturnType<typeof connectHls> | null>(null);
  const playbackIntent = useRef(autoPlay);
  const resumeTime = useRef(0);
  const restore = useRef(false);
  const qualityRef = useRef(-1);
  const failureHandler = useRef(onStreamFailure);
  const activityHandler = useRef(onActivityChange);
  const playingHandler = useRef(onPlayingChange);
  const endedHandler = useRef(onEnded);
  const positionHandler = useRef(onPositionSaved);
  const [attempt, setAttempt] = useState(0);
  const [time, setTime] = useState(0);
  const [duration, setDuration] = useState(0);
  const [buffered, setBuffered] = useState<{ start: number; end: number }[]>([]);
  const [volume, setVolume] = useState(audioPreference.volume);
  const [muted, setMuted] = useState(initialMuted ?? audioPreference.muted);
  const [rate, setRate] = useState(1);
  const [ended, setEnded] = useState(false);
  const [paused, setPaused] = useState(true);
  const [buffering, setBuffering] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [qualities, setQualities] = useState<Quality[]>([]);
  const [quality, setQuality] = useState(-1);
  const src = source?.src;
  const expiresAt = source?.expiresAt;
  const initialHeight = source?.preferences?.initialVariantHeight ?? -1;
  const captions = source?.preferences?.defaultSubtitlesEnabled;
  const language = source?.preferences?.language ?? "ru";
  const mediaKey = continuityKey ?? src;

  useEffect(() => { failureHandler.current = onStreamFailure; }, [onStreamFailure]);
  useEffect(() => { playingHandler.current = onPlayingChange; }, [onPlayingChange]);
  useEffect(() => { endedHandler.current = onEnded; }, [onEnded]);
  useEffect(() => { positionHandler.current = onPositionSaved; }, [onPositionSaved]);
  useEffect(() => { activityHandler.current = onActivityChange; }, [onActivityChange]);

  useLayoutEffect(() => {
    if (!mini) return;
    playbackIntent.current = false;
    videoRef.current?.pause();
  }, [mini]);

  useEffect(() => {
    const video = videoRef.current;
    if (!video) return;
    video.volume = audioPreference.volume;
    video.muted = initialMuted ?? audioPreference.muted;
  }, [audioPreference, initialMuted]);

  useEffect(() => {
    const video = videoRef.current;
    if (!video || !src) return;

    if (lastMedia.current !== mediaKey) {
      lastMedia.current = mediaKey;
      preferMediaSource.current = false;
      playbackIntent.current = autoPlay;
      resumeTime.current = startAt;
      qualityRef.current = initialHeight;
      setQuality(initialHeight);
      setTime(0);
      setDuration(0);
      setEnded(false);
      activityHandler.current?.(false);
    }

    let failed = false;
    let disposed = false;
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

    function updateBuffer() {
      if (!video) return;
      const ranges = Array.from({ length: video.buffered.length }, (_, index) => ({
        start: video.buffered.start(index),
        end: video.buffered.end(index),
      }));
      setBuffered((current) =>
        current.length === ranges.length && current.every((item, index) =>
          item.start === ranges[index].start && item.end === ranges[index].end) ? current : ranges);
    }

    function updateDuration() {
      if (video) setDuration(Number.isFinite(video.duration) ? video.duration : 0);
    }

    function updateVolume() {
      if (!video) return;
      audioPreference.volume = video.volume;
      audioPreference.muted = video.muted || video.volume === 0;
      if (video.volume > 0) audioPreference.lastAudibleVolume = video.volume;
      setVolume(video.volume);
      setMuted(audioPreference.muted);
    }

    function onMetadata() {
      if (!video) return;
      updateDuration();
      if (restore.current) {
        const limit = Number.isFinite(video.duration) ? video.duration : resumeTime.current;
        video.currentTime = Math.min(resumeTime.current, limit);
        restore.current = false;
      }

      if (playbackIntent.current) void playAutomatically(video);
    }

    async function playAutomatically(element: HTMLVideoElement) {
      try {
        await element.play();
      } catch (reason) {
        if (disposed) return;

        if (audioProfile === "shorts") {
          if (!element.muted && reason instanceof DOMException && reason.name === "NotAllowedError") {
            element.muted = true;
            try {
              await element.play();
              return;
            } catch {
              if (disposed) return;
            }
          }
          playbackIntent.current = false;
        }
        setPaused(true);
      }
    }

    const events = {
      loadedmetadata: onMetadata,
      durationchange: updateDuration,
      timeupdate: () => { rememberTime(); updateBuffer(); },
      progress: updateBuffer,
      ratechange: () => { if (video) setRate(video.playbackRate); },
      volumechange: updateVolume,
      waiting: () => {
        if (!failed) setBuffering(true);
        playingHandler.current?.(false);
      },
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
        activityHandler.current?.(true);
        watchExpiration();
      },
      play: () => {
        playbackIntent.current = true;
        setEnded(false);
        setPaused(false);
        watchExpiration();
      },
      pause: () => {
        if (!restore.current && !failed) playbackIntent.current = false;
        clearExpiration();
        setPaused(true);
        playingHandler.current?.(false);
      },
      ended: () => {
        setEnded(true);
        setPaused(true);
        activityHandler.current?.(false);
        clearExpiration();
        playbackIntent.current = false;
        playingHandler.current?.(false);
        if (!failed) endedHandler.current?.();
      },
    };

    for (const [event, listener] of Object.entries(events)) {
      video.addEventListener(event, listener);
    }
    updateVolume();
    setError(null);
    setBuffered([]);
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
    }, captions === undefined ? undefined : { enabled: captions, language });
    engine.current = stream;

    return () => {
      disposed = true;
      clearExpiration();
      rememberTime();
      positionHandler.current?.(resumeTime.current);
      playingHandler.current?.(false);
      for (const [event, listener] of Object.entries(events)) {
        video.removeEventListener(event, listener);
      }
      stream.destroy();
      engine.current = null;
      video.removeAttribute("src");
      video.load();
    };
  }, [src, expiresAt, attempt, mediaKey, autoPlay, audioPreference, audioProfile, startAt, initialHeight, captions, language]);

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
    const video = videoRef.current;
    if (!video || !Number.isFinite(target) || !Number.isFinite(video.duration) ||
        video.duration <= 0 || !video.seekable.length) return 0;

    const before = video.currentTime;
    video.currentTime = Math.max(0, Math.min(target, video.duration));
    setTime(video.currentTime);
    return video.currentTime - before;
  }

  function changeVolume(value: number) {
    const video = videoRef.current;
    if (!video) return;
    video.volume = Math.max(0, Math.min(1, value));
    video.muted = video.volume === 0;
  }

  function toggleMuted() {
    const video = videoRef.current;
    if (!video) return;
    if (video.muted || video.volume === 0) {
      if (video.volume === 0) video.volume = audioPreference.lastAudibleVolume;
      video.muted = false;
    } else {
      video.muted = true;
    }
  }

  function changeRate(value: number) {
    const video = videoRef.current;
    if (!video) return;
    video.defaultPlaybackRate = value;
    video.playbackRate = value;
  }

  function selectQuality(height: number) {
    qualityRef.current = height;
    setQuality(height);
    engine.current?.selectQuality(height);
  }

  return {
    videoRef, time, duration, buffered, volume, muted, rate, paused, ended, buffering, error, qualities, quality,
    seekable: Boolean(videoRef.current?.seekable.length),
    togglePlayback, seek, changeVolume, toggleMuted, changeRate, selectQuality,
    retry: () => setAttempt((value) => value + 1),
  };
}
