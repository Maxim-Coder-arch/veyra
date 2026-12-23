import type Hls from "hls.js";

import { initialCaptionIndex, type CaptionPreference } from "./captions";
import { nativeQualities } from "./manifest";
import type { Quality, StreamFailure } from "./types";

interface StreamCallbacks {
  onQualities: (qualities: Quality[]) => void;
  onFailure: (failure: StreamFailure) => void;
  onSourceChange: () => void;
  onMediaSource: () => void;
  getStartTime: () => number;
}

export function connectHls(
  video: HTMLVideoElement,
  src: string,
  initialQuality: number,
  preferMediaSource: boolean,
  callbacks: StreamCallbacks,
  captions?: CaptionPreference,
) {
  const request = new AbortController();
  const nativeManifest = new AbortController();
  let instance: Hls | undefined;
  let variants: Quality[] = [];
  let selected = initialQuality;
  let native = !preferMediaSource && Boolean(video.canPlayType("application/vnd.apple.mpegurl"));

  function syncNativeCaptions() {
    if (!native || !captions) return;
    const tracks = Array.from(video.textTracks).filter((track) => track.kind === "captions" || track.kind === "subtitles");
    const selected = initialCaptionIndex(tracks, captions);
    tracks.forEach((track, index) => { track.mode = index === selected ? "showing" : "disabled"; });
  }

  function select(height: number, restore = true) {
    selected = height;
    if (native) {
      const next = variants.find((variant) => variant.height === height)?.url ?? src;
      if (video.src !== new URL(next, document.baseURI).href) {
        if (restore) callbacks.onSourceChange();
        video.src = next;
      }
    } else if (instance) {
      const level = instance.levels.findIndex((level) => level.height === height);
      if (level < 0) instance.nextLevel = -1;
      else instance.currentLevel = level;
    }
  }

  function startMediaSource(onUnsupported: StreamFailure) {
    void import("hls.js").then(({ default: Hls }) => {
      if (request.signal.aborted) return;
      if (!Hls.isSupported()) {
        callbacks.onFailure(onUnsupported);
        return;
      }

      callbacks.onMediaSource();
      let recoveryAttempted = false;
      const hls = new Hls({ capLevelToPlayerSize: true, startPosition: callbacks.getStartTime() });
      instance = hls;
      hls.on(Hls.Events.MEDIA_ATTACHED, () => hls.loadSource(src));
      hls.on(Hls.Events.MANIFEST_PARSED, (_, { levels }) => {
        const heights = new Set(levels.map(({ height }) => height).filter((height) => height > 0));
        callbacks.onQualities([...heights].sort((a, b) => a - b).map((height) => ({ height })));
        if (selected >= 0) {
          hls.nextLevel = hls.levels.findIndex((level) => level.height === selected);
        }
      });
      hls.on(Hls.Events.ERROR, (_, data) => {
        if (!data.fatal) return;
        if (data.type === Hls.ErrorTypes.MEDIA_ERROR && !recoveryAttempted) {
          recoveryAttempted = true;
          hls.recoverMediaError();
          return;
        }

        const status = data.response?.code;
        const segment = data.details === Hls.ErrorDetails.FRAG_LOAD_ERROR;
        if (segment && status === 403) {
          callbacks.onFailure("segment-forbidden");
        } else if (!segment && (status === 401 || status === 403 || status === 404)) {
          callbacks.onFailure("unavailable");
        } else {
          callbacks.onFailure("playback");
        }
      });
      if (captions) {
        hls.subtitleDisplay = captions.enabled;
        hls.on(Hls.Events.SUBTITLE_TRACKS_UPDATED, (_, { subtitleTracks }) => {
          const index = initialCaptionIndex(subtitleTracks.map((track) => ({
            language: track.lang, default: track.default,
          })), captions);
          // hls.js selects its default track immediately after emitting this event.
          queueMicrotask(() => {
            if (request.signal.aborted) return;
            hls.subtitleTrack = index;
            hls.subtitleDisplay = index >= 0;
          });
        });
      }
      hls.attachMedia(video);
    }).catch(() => {
      if (!request.signal.aborted) callbacks.onFailure("playback");
    });
  }

  function onNativeError() {
    native = false;
    nativeManifest.abort();
    video.removeEventListener("error", onNativeError);
    const reason = video.error?.code === MediaError.MEDIA_ERR_NETWORK ? "native-network" : "playback";
    callbacks.onSourceChange();
    video.removeAttribute("src");
    video.load();
    startMediaSource(reason);
  }

  if (native) {
    video.textTracks.addEventListener("addtrack", syncNativeCaptions);
    video.addEventListener("loadedmetadata", syncNativeCaptions);
    video.addEventListener("error", onNativeError);
    if (initialQuality < 0) select(initialQuality, false);
    void fetch(src, { signal: nativeManifest.signal })
      .then(async (response) => {
        if (nativeManifest.signal.aborted) return;
        if (!response.ok) {
          if (initialQuality >= 0) select(-1);
          return;
        }

        variants = nativeQualities(await response.text(), response.url);
        if (nativeManifest.signal.aborted) return;
        callbacks.onQualities(variants);
        if (initialQuality >= 0) select(selected);
      })
      .catch(() => {
        if (!nativeManifest.signal.aborted && initialQuality >= 0) select(-1);
      });
  } else {
    startMediaSource("unsupported");
  }

  return {
    selectQuality: select,
    destroy() {
      request.abort();
      nativeManifest.abort();
      video.removeEventListener("error", onNativeError);
      video.removeEventListener("loadedmetadata", syncNativeCaptions);
      video.textTracks.removeEventListener("addtrack", syncNativeCaptions);
      instance?.destroy();
    },
  };
}
