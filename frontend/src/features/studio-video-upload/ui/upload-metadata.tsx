"use client";

import type { Category } from "@/entities/category";
import type { VideoFields } from "@/entities/video/studio";
import { workspace } from "@/shared/ui/workspace";

import styles from "./video-upload.module.scss";

export const emptyVideoFields: VideoFields = { title: "", description: "", categoryId: "", thumbnailUrl: null };

export function UploadMetadata({ values, categories, disabled, onChange }: {
  values: VideoFields;
  categories: Category[];
  disabled: boolean;
  onChange: (value: VideoFields) => void;
}) {
  return (
    <section aria-labelledby="upload-metadata-title" className={workspace.panel}>
      <h2 id="upload-metadata-title">Информация о видео</h2>
      <div className={workspace.field}>
        <label htmlFor="upload-title">Название</label>
        <input disabled={disabled} id="upload-title" maxLength={200} onChange={(event) => onChange({ ...values, title: event.target.value })} required value={values.title} />
      </div>
      <div className={workspace.field}>
        <label htmlFor="upload-description">Описание</label>
        <textarea disabled={disabled} id="upload-description" maxLength={5000} onChange={(event) => onChange({ ...values, description: event.target.value })} rows={4} value={values.description} />
      </div>
      <div className={workspace.field}>
        <label htmlFor="upload-category">Категория</label>
        <select disabled={disabled || !categories.length} id="upload-category" onChange={(event) => onChange({ ...values, categoryId: event.target.value })} required value={values.categoryId}>
          <option value="">Выберите категорию</option>
          {categories.map(({ id, name }) => <option key={id} value={id}>{name}</option>)}
        </select>
      </div>
      <div className={workspace.field}>
        <label htmlFor="upload-thumbnail">Обложка по ссылке</label>
        <input aria-describedby="upload-thumbnail-help" disabled={disabled} id="upload-thumbnail" maxLength={2000} onChange={(event) => onChange({ ...values, thumbnailUrl: event.target.value || null })} placeholder="https://" type="url" value={values.thumbnailUrl ?? ""} />
        <small id="upload-thumbnail-help">Загрузка файла обложки пока недоступна.</small>
      </div>
      <div className={styles.visibility}>
        <strong>Видимость</strong>
        <span>Приватное видео</span>
      </div>
    </section>
  );
}
