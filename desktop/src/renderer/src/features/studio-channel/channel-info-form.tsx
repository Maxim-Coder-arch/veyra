import { Save } from "lucide-react";
import { useState, type FormEvent } from "react";

import type { ChannelFields } from "@/entities/channel";
import { workspace } from "@/shared/ui/workspace";

const nameLimit = 100;
const slugMinimum = 3;
const slugLimit = 50;
const descriptionLimit = 1000;
const slugPattern = /^[a-z0-9]+(?:-[a-z0-9]+)*$/;

export const ChannelInfoForm = ({
  busy,
  dirty,
  values,
  onChange,
  onSave,
}: {
  busy: boolean;
  dirty: boolean;
  values: ChannelFields;
  onChange: (fields: ChannelFields) => void;
  onSave: (fields: ChannelFields) => void;
}) => {
  const [validation, setValidation] = useState("");

  const change = (name: keyof ChannelFields, value: string) => {
    setValidation("");
    onChange({ ...values, [name]: value });
  };

  const submit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    if (busy || !dirty) return;

    const name = values.name.trim();
    const slug = values.slug.trim().toLowerCase();
    const description = values.description?.trim() || null;
    if (!name || name.length > nameLimit) {
      setValidation("Введите название канала до 100 символов.");
    } else if (slug.length < slugMinimum || slug.length > slugLimit || !slugPattern.test(slug)) {
      setValidation("Slug должен содержать от 3 до 50 латинских букв, цифр или дефисов между словами.");
    } else if (description && description.length > descriptionLimit) {
      setValidation("Описание канала должно содержать не более 1000 символов.");
    } else {
      setValidation("");
      onSave({ name, slug, description });
    }
  };

  return (
    <form aria-busy={busy} aria-labelledby="studio-channel-info" className={workspace.panel} onSubmit={submit}>
      <div className={workspace.sectionHeading}>
        <h2 id="studio-channel-info">Основная информация</h2>
      </div>
      <div className={workspace.field}>
        <label htmlFor="studio-channel-name">Название</label>
        <input
          id="studio-channel-name"
          maxLength={nameLimit}
          onChange={(event) => change("name", event.target.value)}
          readOnly={busy}
          required
          value={values.name}
        />
      </div>
      <div className={workspace.field}>
        <label htmlFor="studio-channel-slug">Slug</label>
        <input
          aria-describedby="studio-channel-slug-hint"
          autoCapitalize="none"
          id="studio-channel-slug"
          maxLength={slugLimit}
          onChange={(event) => change("slug", event.target.value)}
          readOnly={busy}
          required
          spellCheck={false}
          value={values.slug}
        />
        <small id="studio-channel-slug-hint">Уникальное имя канала. Латиница, цифры и дефисы.</small>
      </div>
      <div className={workspace.field}>
        <label htmlFor="studio-channel-description">Описание</label>
        <textarea
          id="studio-channel-description"
          maxLength={descriptionLimit}
          onChange={(event) => change("description", event.target.value)}
          readOnly={busy}
          rows={5}
          value={values.description ?? ""}
        />
      </div>
      {validation && (
        <p className={workspace.error} role="alert">
          {validation}
        </p>
      )}
      <div className={workspace.actions}>
        <button className={workspace.primary} disabled={busy || !dirty} type="submit">
          <Save aria-hidden="true" /> {busy ? "Подождите…" : "Сохранить данные канала"}
        </button>
      </div>
    </form>
  );
};
