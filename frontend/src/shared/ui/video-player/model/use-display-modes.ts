import { useEffect, useState, type RefObject } from "react";

interface SafariVideo extends HTMLVideoElement {
  webkitSupportsFullscreen?: boolean;
  webkitEnterFullscreen?: () => void;
  webkitExitFullscreen?: () => void;
  webkitSetPresentationMode?: (mode: "inline" | "picture-in-picture") => void;
  webkitSupportsPresentationMode?: (mode: "picture-in-picture") => boolean;
  webkitPresentationMode?: string;
}

export function useDisplayModes(
  containerRef: RefObject<HTMLDivElement | null>,
  videoRef: RefObject<HTMLVideoElement | null>,
  mini: boolean,
) {
  const [fullscreen, setFullscreen] = useState(false);
  const [pip, setPip] = useState(false);
  const [canPip, setCanPip] = useState(false);
  const [canFullscreen, setCanFullscreen] = useState(false);
  const [error, setError] = useState("");

  useEffect(() => {
    const video: SafariVideo | null = videoRef.current;
    if (!video) return;
    const updateFullscreen = () => setFullscreen(document.fullscreenElement === containerRef.current);
    const enterSafari = () => setFullscreen(true);
    const leaveSafari = () => setFullscreen(false);
    const enterPip = () => setPip(true);
    const leavePip = () => setPip(false);
    const updatePresentation = () => setPip(video.webkitPresentationMode === "picture-in-picture");
    const updateSupport = () => {
      setCanFullscreen(Boolean(document.fullscreenEnabled || video.webkitSupportsFullscreen));
      setCanPip(video.readyState >= HTMLMediaElement.HAVE_METADATA && Boolean(
        (document.pictureInPictureEnabled && video.requestPictureInPicture) ||
        video.webkitSupportsPresentationMode?.("picture-in-picture")
      ));
    };

    const events = {
      webkitbeginfullscreen: enterSafari,
      webkitendfullscreen: leaveSafari,
      enterpictureinpicture: enterPip,
      leavepictureinpicture: leavePip,
      webkitpresentationmodechanged: updatePresentation,
      loadedmetadata: updateSupport,
      emptied: updateSupport,
    };
    document.addEventListener("fullscreenchange", updateFullscreen);
    for (const [event, listener] of Object.entries(events)) video.addEventListener(event, listener);
    updateSupport();
    return () => {
      document.removeEventListener("fullscreenchange", updateFullscreen);
      for (const [event, listener] of Object.entries(events)) video.removeEventListener(event, listener);
    };
  }, [containerRef, videoRef]);

  useEffect(() => {
    if (!mini) return;
    const video: SafariVideo | null = videoRef.current;
    if (document.fullscreenElement === containerRef.current) void document.exitFullscreen().catch(() => undefined);
    if (document.pictureInPictureElement === video) void document.exitPictureInPicture().catch(() => undefined);
    if (video?.webkitPresentationMode === "picture-in-picture") {
      try { video.webkitSetPresentationMode?.("inline"); }
      catch { setError("Не удалось закрыть картинку в картинке."); }
    }
  }, [mini, containerRef, videoRef]);

  async function toggleFullscreen() {
    const container = containerRef.current;
    const video: SafariVideo | null = videoRef.current;
    if (!container || !video || mini) return;
    setError("");
    try {
      if (document.fullscreenElement === container) await document.exitFullscreen();
      else if (fullscreen && video.webkitExitFullscreen) video.webkitExitFullscreen();
      else if (document.fullscreenEnabled && container.requestFullscreen) await container.requestFullscreen();
      else if (video.webkitSupportsFullscreen) video.webkitEnterFullscreen?.();
    } catch {
      setError("Полноэкранный режим сейчас недоступен.");
    }
  }

  async function togglePip() {
    const video: SafariVideo | null = videoRef.current;
    if (!video || !canPip || mini) return;
    setError("");
    try {
      if (document.pictureInPictureElement === video) await document.exitPictureInPicture();
      else if (document.pictureInPictureEnabled && video.requestPictureInPicture) await video.requestPictureInPicture();
      else video.webkitSetPresentationMode?.(pip ? "inline" : "picture-in-picture");
    } catch {
      setError("Не удалось переключить режим «Картинка в картинке».");
    }
  }

  return { fullscreen, pip, canPip, canFullscreen, error, toggleFullscreen, togglePip };
}
