"use client";

import { useId } from "react";

import { SelectMenu } from "@/shared/ui/select-menu";
import { workspace } from "@/shared/ui/workspace";

import type { VideoFields, VideoVisibility } from ".";
import styles from "./metadata-fields.module.scss";

const visibilityOptions = [
  { value: "Public", label: "Публичное", detail: "Готовое видео доступно всем и появляется в общей выдаче." },
  { value: "Unlisted", label: "По ссылке", detail: "Готовое видео доступно по прямой ссылке." },
  { value: "Private", label: "Приватное", detail: "Видео доступно только вам." },
] as const satisfies readonly { value: VideoVisibility; label: string; detail: string }[];

export function VideoMetadataFields({
  values, categories, categoriesLoading, categoriesFailed, disabled, onChange,
  errors, showLimits, visibilityEditable = true,
}: {
  values: VideoFields;
  categories: readonly { id: string; name: string }[];
  categoriesLoading?: boolean;
  categoriesFailed?: boolean;
  disabled: boolean;
  onChange: (value: VideoFields) => void;
  errors?: Partial<Record<"title" | "description" | "categoryId", string>>;
  showLimits?: boolean;
  visibilityEditable?: boolean;
}) {
  const prefix = useId();
  const unavailable = Boolean(values.categoryId && !categories.some(({ id }) => id === values.categoryId));
  const options = [
    { value: "", label: "Выберите категорию" },
    ...categories.map(({ id, name }) => ({ value: id, label: name })),
  ];
  if (unavailable) options.push({ value: values.categoryId, label: "Категория недоступна" });

  return (
    <>
      <div className={workspace.field}>
        <label htmlFor={`${prefix}-title`}>Название</label>
        <input aria-describedby={errors?.title || showLimits ? `${prefix}-title-info` : undefined}
          aria-invalid={Boolean(errors?.title)} disabled={disabled} id={`${prefix}-title`} maxLength={200} onChange={(event) => onChange({ ...values, title: event.target.value })} required value={values.title} />
        {errors?.title || showLimits ? <small id={`${prefix}-title-info`} role={errors?.title ? "alert" : undefined}>
          {errors?.title ?? `${values.title.length} / 200`}
        </small> : null}
      </div>
      <div className={workspace.field}>
        <label htmlFor={`${prefix}-description`}>Описание</label>
        <textarea aria-describedby={errors?.description || showLimits ? `${prefix}-description-info` : undefined}
          aria-invalid={Boolean(errors?.description)} disabled={disabled} id={`${prefix}-description`} maxLength={5000} onChange={(event) => onChange({ ...values, description: event.target.value })} rows={4} value={values.description} />
        {errors?.description || showLimits ? <small id={`${prefix}-description-info`} role={errors?.description ? "alert" : undefined}>
          {errors?.description ?? `${values.description.length} / 5000`}
        </small> : null}
      </div>

      <div className={workspace.field}>
        <strong className={styles.label}>Категория</strong>
        <SelectMenu
          disabled={disabled || categoriesLoading || categoriesFailed || !categories.length}
          label="Категория"
          onChange={(categoryId) => onChange({ ...values, categoryId })}
          options={options}
          placement="below"
          value={values.categoryId}
        />
        {errors?.categoryId ? <small role="alert">{errors.categoryId}</small> : categoriesLoading ? <small role="status">Загружаем категории…</small> :
          categoriesFailed ? <small>Категории временно недоступны.</small> :
          !categories.length ? <small>Доступных категорий пока нет.</small> :
          unavailable ? <small>Выбранная категория недоступна. Выберите другую.</small> : null}
      </div>

      <fieldset className={styles.visibility} disabled={disabled || !visibilityEditable}>
        <legend className={styles.label}>Видимость</legend>
        {!visibilityEditable && <small className={workspace.muted}>Изменение видимости доступно после обработки.</small>}
        {visibilityOptions.map(({ value, label, detail }) => (
          <label className={styles.choice} key={value}>
            <input checked={values.visibility === value} name={`${prefix}-visibility`} onChange={() => onChange({ ...values, visibility: value })} type="radio" value={value} />
            <span><strong>{label}</strong><small>{detail}</small></span>
          </label>
        ))}
      </fieldset>
    </>
  );
}
