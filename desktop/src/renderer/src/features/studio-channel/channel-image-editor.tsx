import { ImageIcon, Trash2, Upload } from "lucide-react";
import { useId, useRef, useState } from "react";

import type { ChannelImageKind } from "@/entities/channel";
import { workspace } from "@/shared/ui/workspace";

import styles from "./channel-image-editor.module.scss";

const imageTypes = ["image/jpeg", "image/png", "image/webp"];
const imageExtension = /\.(jpe?g|png|webp)$/i;

export const ChannelImageEditor = ({
  kind,
  source,
  hasImage,
  file,
  busy,
  onSelect,
  onUpload,
  onRemove,
}: {
  kind: ChannelImageKind;
  source: string | null;
  hasImage: boolean;
  file: File | null;
  busy: boolean;
  onSelect: (file: File | null) => void;
  onUpload: (file: File) => void;
  onRemove: () => void;
}) => {
  const id = useId();
  const input = useRef<HTMLInputElement>(null);
  const [error, setError] = useState("");
  const heading = kind === "avatar" ? "Аватар" : "Обложка";
  const limit = kind === "avatar" ? 3 : 5;

  const choose = (candidate: File | undefined) => {
    if (!candidate) return;
    const validType = candidate.type ? imageTypes.includes(candidate.type) : imageExtension.test(candidate.name);
    if (!validType || !candidate.size || candidate.size > limit * 1024 * 1024) {
      setError(`Выберите JPEG, PNG или WebP размером до ${limit} МБ.`);
      return;
    }
    setError("");
    onSelect(candidate);
  };

  return (
    <section aria-labelledby={id} className={styles.editor}>
      <h3 id={id}>{heading}</h3>
      <div className={styles.frame} data-kind={kind}>
        <ImageIcon aria-hidden="true" />
        {source && (
          <img
            alt={`${heading} канала`}
            key={source}
            src={source}
            onError={(event) => {
              event.currentTarget.setAttribute("data-unavailable", "");
            }}
          />
        )}
      </div>
      <p className={workspace.muted}>JPEG, PNG или WebP · до {limit} МБ</p>
      <input
        accept={imageTypes.join(",")}
        disabled={busy}
        hidden
        onChange={(event) => {
          choose(event.target.files?.[0]);
          event.target.value = "";
        }}
        ref={input}
        type="file"
      />
      <div className={workspace.actions}>
        <button className={workspace.button} disabled={busy} onClick={() => input.current?.click()} type="button">
          <Upload aria-hidden="true" /> {hasImage || file ? "Заменить" : "Выбрать файл"}
        </button>
        {file ? (
          <>
            <button
              className={workspace.primary}
              disabled={busy}
              onClick={() => {
                setError("");
                onUpload(file);
              }}
              type="button"
            >
              Сохранить фото
            </button>
            <button
              className={workspace.button}
              disabled={busy}
              onClick={() => {
                setError("");
                onSelect(null);
              }}
              type="button"
            >
              Отмена
            </button>
          </>
        ) : (
          hasImage && (
            <button
              aria-label={kind === "avatar" ? "Удалить аватар" : "Удалить обложку"}
              className={workspace.iconButton}
              disabled={busy}
              onClick={() => {
                setError("");
                onRemove();
              }}
              title="Удалить изображение"
              type="button"
            >
              <Trash2 aria-hidden="true" />
            </button>
          )
        )}
      </div>
      {file && <p className={workspace.muted}>{file.name}</p>}
      {error && (
        <p className={workspace.error} role="alert">
          {error}
        </p>
      )}
    </section>
  );
};
