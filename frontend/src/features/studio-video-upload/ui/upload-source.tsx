"use client";

import { CloudUpload, Film } from "lucide-react";
import { useId, useRef, useState } from "react";

import { useObjectUrl } from "@/shared/lib/object-url";
import { workspace } from "@/shared/ui/workspace";

import { acceptVideo } from "../model/file";
import styles from "./video-upload.module.scss";

const bytes = new Intl.NumberFormat("ru-RU", { maximumFractionDigits: 1 });
export const formatVideoSize = (size: number) => `${bytes.format(size / 1024 ** 2)} МиБ`;

export function UploadSource({ file, disabled, resume, onSelect }: {
  file: File | null;
  disabled: boolean;
  resume: boolean;
  onSelect: (file: File) => void;
}) {
  const input = useRef<HTMLInputElement>(null);
  const title = useId();
  const [dragging, setDragging] = useState(false);
  const preview = useObjectUrl(file);
  const [unplayable, setUnplayable] = useState<string | null>(null);

  return (
    <section aria-labelledby={title} className={workspace.panel}>
      <div className={workspace.sectionHeading}>
        <h2 id={title}>Исходный файл</h2>
        <p className={workspace.muted}>{resume ? "Для продолжения выберите тот же исходный файл." : "MP4, MOV, WebM или MKV · до 2 ГБ"}</p>
      </div>
      {preview && preview !== unplayable && (
        <video aria-label="Предпросмотр видео" className={styles.preview} controls key={preview} onError={() => setUnplayable(preview)} playsInline preload="metadata" src={preview} />
      )}
      {file && (
        <div className={styles.file}>
          <Film aria-hidden="true" />
          <span><strong>{file.name}</strong><small>{formatVideoSize(file.size)}</small></span>
        </div>
      )}
      {preview && preview === unplayable && <p className={workspace.muted}>Браузер не может воспроизвести это видео. Формат поддерживается для загрузки.</p>}
      <div
        className={styles.dropzone}
        data-dragging={dragging}
        onDragLeave={(event) => {
          if (!(event.relatedTarget instanceof Node) || !event.currentTarget.contains(event.relatedTarget)) setDragging(false);
        }}
        onDragOver={(event) => {
          event.preventDefault();
          event.dataTransfer.dropEffect = disabled ? "none" : "copy";
          if (!disabled) setDragging(true);
        }}
        onDrop={(event) => {
          event.preventDefault();
          setDragging(false);
          const chosen = event.dataTransfer.files[0];
          if (chosen && !disabled) onSelect(chosen);
        }}
      >
        <CloudUpload aria-hidden="true" />
        <p>{resume ? "Перетащите исходный файл сюда" : "Перетащите видео сюда"}</p>
        <input
          accept={acceptVideo}
          disabled={disabled}
          hidden
          onChange={(event) => {
            const chosen = event.target.files?.[0];
            event.target.value = "";
            if (chosen) onSelect(chosen);
          }}
          ref={input}
          type="file"
        />
        <button className={workspace.button} disabled={disabled} onClick={() => input.current?.click()} type="button">
          {resume ? "Выбрать исходный файл" : file ? "Заменить файл" : "Выбрать видео"}
        </button>
      </div>
    </section>
  );
}
