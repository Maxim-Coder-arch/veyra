export class PartTransferError extends Error {
  constructor(public readonly status: number) {
    super(status === 0
      ? "Хранилище недоступно из браузера. Проверьте соединение и повторите загрузку."
      : `Хранилище отклонило передачу части (HTTP ${status}).`);
  }
}

// The presigned URL authenticates this request. Never send the Veyra token or cookies to S3.
export function putPart(url: string, part: Blob, signal: AbortSignal, onProgress: (loaded: number) => void) {
  return new Promise<void>((resolve, reject) => {
    signal.throwIfAborted();

    const destination = new URL(url);
    if (!["http:", "https:"].includes(destination.protocol) || destination.origin === window.location.origin) {
      reject(new Error("Сервер вернул некорректный адрес хранилища."));
      return;
    }

    const request = new XMLHttpRequest();
    const abort = () => request.abort();
    request.open("PUT", url);
    request.timeout = 10 * 60 * 1000;
    request.withCredentials = false;
    request.upload.onprogress = ({ loaded }) => onProgress(loaded);
    request.onload = () => {
      if (request.status >= 200 && request.status < 300) resolve();
      else reject(new PartTransferError(request.status));
    };
    request.onerror = request.ontimeout = () => reject(new PartTransferError(0));
    request.onabort = () => reject(signal.reason ?? new DOMException("Aborted", "AbortError"));
    request.onloadend = () => signal.removeEventListener("abort", abort);
    signal.addEventListener("abort", abort, { once: true });
    try {
      request.send(part);
    } catch (error) {
      signal.removeEventListener("abort", abort);
      reject(error);
    }
  });
}
