"use client";

import { useId } from "react";

import { VideoMetadataFields } from "@/entities/video/studio/metadata-fields";
import type { VideoFields } from "@/entities/video/studio";
import { workspace } from "@/shared/ui/workspace";

import { maxShortDurationSeconds, type UploadContentType } from "../model/upload-payload";
import styles from "./video-upload.module.scss";

export const emptyVideoFields: VideoFields = {
  title: "", description: "", categoryId: "", visibility: "Private",
};

const contentTypeOptions = [
  { value: "Video", label: "Обычное видео", detail: "Без ограничения по длительности. Формат загрузки не меняется." },
  { value: "Short", label: "Shorts", detail: `Короткое видео длительностью до ${maxShortDurationSeconds} секунд включительно.` },
] as const satisfies readonly { value: UploadContentType; label: string; detail: string }[];

export function UploadMetadata({ contentType, onContentTypeChange, ...props }: Parameters<typeof VideoMetadataFields>[0] & {
  contentType: UploadContentType;
  onContentTypeChange: (value: UploadContentType) => void;
}) {
  const prefix = useId();

  return (
    <section aria-labelledby="upload-metadata-title" className={workspace.panel}>
      <h2 id="upload-metadata-title">Информация о видео</h2>
      <fieldset className={styles.types} disabled={props.disabled}>
        <legend className={styles.label}>Тип контента</legend>
        {contentTypeOptions.map(({ value, label, detail }) => (
          <label className={styles.choice} key={value}>
            <input checked={contentType === value} name={`${prefix}-content-type`} onChange={() => onContentTypeChange(value)} type="radio" value={value} />
            <span><strong>{label}</strong><small>{detail}</small></span>
          </label>
        ))}
      </fieldset>
      {contentType === "Short" && (
        <p className={workspace.muted}>
          Лимит Shorts — {maxShortDurationSeconds} секунд. Длительность проверяется на клиенте (если доступна) и на сервере после загрузки.
        </p>
      )}
      <VideoMetadataFields {...props} />
    </section>
  );
}
