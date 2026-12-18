import type { PartUrl, UploadSession } from "../api/upload-api";

const parallelParts = 4;
const maxAttempts = 4;

export function getPartSize(session: UploadSession, number: number) {
  return Math.min(session.partSize, session.fileSize - (number - 1) * session.partSize);
}

export function remainingParts(session: UploadSession) {
  if (
    !Number.isSafeInteger(session.partSize) || session.partSize <= 0 ||
    !Number.isSafeInteger(session.fileSize) || session.fileSize <= 0 ||
    session.totalParts !== Math.ceil(session.fileSize / session.partSize) ||
    session.totalParts > 10_000
  ) {
    throw new Error("Сервер вернул некорректный план загрузки.");
  }

  const uploaded = new Map(session.uploadedParts.map(({ partNumber, size }) => [partNumber, size]));
  return Array.from({ length: session.totalParts }, (_, index) => index + 1)
    .filter((number) => uploaded.get(number) !== getPartSize(session, number));
}

export function isUploadActive(status: UploadSession["status"]) {
  return status === "Initiated" || status === "Uploading" || status === "Completing";
}

export function waitToRetry(ms: number, signal: AbortSignal) {
  return new Promise<void>((resolve, reject) => {
    signal.throwIfAborted();

    function abort() {
      clearTimeout(timer);
      reject(signal.reason);
    }

    const timer = setTimeout(() => {
      signal.removeEventListener("abort", abort);
      resolve();
    }, ms);
    signal.addEventListener("abort", abort, { once: true });
  });
}

interface Transfer {
  initial: UploadSession;
  file: File | null;
  signal: AbortSignal;
  getState: () => Promise<UploadSession>;
  getUrls: (parts: number[]) => Promise<PartUrl[]>;
  send: (url: string, part: Blob, progress: (loaded: number) => void) => Promise<void>;
  complete: () => Promise<UploadSession>;
  retryable: (error: unknown) => boolean;
  onSession: (session: UploadSession) => void;
  onProgress: (sent: number) => void;
  onPhase: (phase: "uploading" | "completing") => void;
  wait?: typeof waitToRetry;
}

class ExpiredPartUrl extends Error {}

export async function uploadMultipart({
  initial, file, signal, getState, getUrls, send, complete, retryable,
  onSession, onProgress, onPhase, wait = waitToRetry,
}: Transfer): Promise<UploadSession> {
  let session = initial;
  let rounds = 0;
  signal.throwIfAborted();
  onSession(session);

  while (session.status === "Initiated" || session.status === "Uploading") {
    const missing = remainingParts(session);
    if (!missing.length || !file) break;
    if (file.size !== session.fileSize) throw new Error("Размер выбранного файла не совпадает с сессией.");

    const progress = new Map<number, number>();
    const confirmed = session.fileSize - missing.reduce((bytes, number) => bytes + getPartSize(session, number), 0);
    const report = () => onProgress(confirmed + Array.from(progress.values()).reduce((a, b) => a + b, 0));
    onPhase("uploading");
    report();

    for (let offset = 0; offset < missing.length; offset += parallelParts) {
      signal.throwIfAborted();
      const numbers = missing.slice(offset, offset + parallelParts);
      const urls = new Map((await getUrls(numbers)).map((item) => [item.partNumber, item]));
      const results = await Promise.allSettled(numbers.map(async (number) => {
        signal.throwIfAborted();
        const signed = urls.get(number);
        if (!signed) throw new Error("Не получена ссылка на одну из частей видео.");
        if (Date.parse(signed.expiresAt) <= Date.now()) throw new ExpiredPartUrl();

        const start = (number - 1) * session.partSize;
        const size = getPartSize(session, number);
        await send(signed.url, file.slice(start, start + size), (loaded) => {
          progress.set(number, Math.min(loaded, size));
          report();
        });
        progress.set(number, size);
        report();
      }));

      signal.throwIfAborted();
      const failures = results.filter((result) => result.status === "rejected");
      const fatal = failures.find(({ reason }) => !(reason instanceof ExpiredPartUrl) && !retryable(reason));
      if (fatal) throw fatal.reason;

      // A lost response can mean a successful PUT. Re-discover all accepted parts before retrying.
      if (failures.length) {
        if (rounds >= maxAttempts - 1) {
          const reason = failures[0].reason;
          throw reason instanceof ExpiredPartUrl ? new Error("Ссылки на части истекли. Повторите загрузку.") : reason;
        }
        await wait(400 * 2 ** rounds, signal);
        break;
      }
    }

    signal.throwIfAborted();
    session = await getState();
    onSession(session);
    rounds += 1;
    if (rounds >= maxAttempts && isUploadActive(session.status) &&
      session.status !== "Completing" && remainingParts(session).length) {
      throw new Error("Хранилище ещё не подтвердило все части. Повторите загрузку.");
    }
  }

  if (session.status !== "Completing" &&
      (!isUploadActive(session.status) || remainingParts(session).length)) {
    return session;
  }

  onProgress(session.fileSize);
  onPhase("completing");

  // A conflict may be the response to a concurrent or previously successful Complete request.
  for (let attempt = 0; attempt < maxAttempts; attempt += 1) {
    signal.throwIfAborted();
    try {
      session = await complete();
      onSession(session);
      return session;
    } catch (error) {
      signal.throwIfAborted();
      session = await getState();
      onSession(session);
      if (!isUploadActive(session.status)) return session;
      if (attempt === maxAttempts - 1 || !retryable(error)) throw error;
      if (session.status !== "Completing" && remainingParts(session).length) return session;
      await wait(500 * 2 ** attempt, signal);
    }
  }

  return session;
}
