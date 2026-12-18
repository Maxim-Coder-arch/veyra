export const maxShortDurationSeconds = 180;

export type UploadContentType = "Video" | "Short";

export interface CreateUploadPayloadInput<Visibility extends string> {
  title: string;
  categoryId: string;
  visibility: Visibility;
  fileName: string;
  fileSize: number;
  mimeType: string;
  contentType: UploadContentType;
}

export function buildCreateUploadPayload<Visibility extends string>(input: CreateUploadPayloadInput<Visibility>) {
  return {
    title: input.title,
    categoryId: input.categoryId,
    visibility: input.visibility,
    fileName: input.fileName,
    fileSize: input.fileSize,
    contentType: input.contentType,
    mimeType: input.mimeType,
  };
}

export function formatVideoDuration(seconds: number) {
  const total = Math.max(0, Math.round(seconds));
  const minutes = Math.floor(total / 60);
  const rest = total % 60;
  return `${minutes}:${String(rest).padStart(2, "0")}`;
}

export function shortDurationError(durationSeconds: number | null, contentType: UploadContentType) {
  if (contentType !== "Short" || durationSeconds === null || !Number.isFinite(durationSeconds)) return null;
  return durationSeconds > maxShortDurationSeconds
    ? `Длительность Shorts не может превышать ${maxShortDurationSeconds} секунд (выбрано ${formatVideoDuration(durationSeconds)}).`
    : null;
}
