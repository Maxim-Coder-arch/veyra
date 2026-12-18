const metadataTimeoutMs = 5000;

// Reads the duration the browser can determine from file metadata.
// Returns null when the container is unsupported by the browser or the metadata is unreadable.
export function readVideoDuration(file: File): Promise<number | null> {
  return new Promise((resolve) => {
    if (typeof document === "undefined" || typeof URL === "undefined" || typeof URL.createObjectURL !== "function") {
      resolve(null);
      return;
    }

    const url = URL.createObjectURL(file);
    const video = document.createElement("video");
    let settled = false;
    let timer: ReturnType<typeof setTimeout> | undefined;

    const finish = (value: number | null) => {
      if (settled) return;
      settled = true;
      clearTimeout(timer);
      video.removeEventListener("loadedmetadata", onMetadata);
      video.removeEventListener("error", onError);
      video.removeAttribute("src");
      video.load();
      URL.revokeObjectURL(url);
      resolve(value);
    };

    const onMetadata = () => {
      const duration = video.duration;
      finish(typeof duration === "number" && Number.isFinite(duration) && duration > 0 ? duration : null);
    };
    const onError = () => finish(null);
    timer = setTimeout(() => finish(null), metadataTimeoutMs);

    video.preload = "metadata";
    video.muted = true;
    video.addEventListener("loadedmetadata", onMetadata);
    video.addEventListener("error", onError);
    video.src = url;
  });
}
