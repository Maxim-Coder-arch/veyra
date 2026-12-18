const formats: Readonly<Record<string, string>> = {
  mp4: "video/mp4",
  mov: "video/quicktime",
  webm: "video/webm",
  mkv: "video/x-matroska",
};

const maxFileSize = 2 * 1024 ** 3;
const hashBlockSize = 8 * 1024 ** 2;
export const acceptVideo = ".mp4,.mov,.webm,.mkv";

export const videoContentType = (file: File) => {
  const extension = file.name.split(".").pop()?.toLowerCase();
  const contentType = extension && Object.hasOwn(formats, extension) ? formats[extension] : undefined;
  if (!contentType || !file.name.includes(".")) throw new Error("Выберите видео в формате MP4, MOV, WebM или MKV.");
  if (!file.size || file.size > maxFileSize) throw new Error("Файл должен быть больше нуля и не превышать 2 ГБ.");
  if (file.name.trim() !== file.name || file.name.length > 255 || /[\x00-\x1f\x7f/\\]/.test(file.name)) {
    throw new Error(
      "Проверьте имя файла. Оно должно содержать до 255 символов без разделителей пути и управляющих символов.",
    );
  }
  return contentType;
};

const movieBoxes = new Set(["ftyp", "moov", "mdat", "free", "skip", "wide", "pnot", "uuid", "moof"]);

export const validateVideoHeader = async (file: File, contentType: string) => {
  const header = new Uint8Array(await file.slice(0, 12).arrayBuffer());
  const ebml = header[0] === 0x1a && header[1] === 0x45 && header[2] === 0xdf && header[3] === 0xa3;
  const movie = header.length >= 8 && movieBoxes.has(String.fromCharCode(...header.subarray(4, 8)));
  const valid = contentType === "video/webm" || contentType === "video/x-matroska" ? ebml : movie;

  if (!valid) throw new Error("Содержимое файла не похоже на указанный видеоформат.");
};

export const videoFingerprint = async (file: File, signal: AbortSignal) => {
  const crypto = globalThis.crypto?.subtle;
  if (!crypto) throw new Error("Для безопасной проверки файла откройте Studio по HTTPS.");
  const hashes = new Uint8Array(Math.ceil(file.size / hashBlockSize) * 32);

  for (let offset = 0; offset < file.size; offset += hashBlockSize) {
    signal.throwIfAborted();
    const chunk = await file.slice(offset, offset + hashBlockSize).arrayBuffer();
    const hash = await crypto.digest("SHA-256", chunk);
    hashes.set(new Uint8Array(hash), offset / hashBlockSize * 32);
  }

  signal.throwIfAborted();
  const hash = await crypto.digest("SHA-256", hashes);
  return Array.from(new Uint8Array(hash), (byte) => byte.toString(16).padStart(2, "0")).join("");
};
