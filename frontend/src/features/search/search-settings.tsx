import { Modal } from "@/shared/ui/modal";
import { contentTypes } from "./contracts";
import { durations, periods, scopes, type Preferences } from "./preferences";
import styles from "./settings.module.scss";

const labels = { Video: "Видео", Short: "Shorts", Channel: "Каналы", Category: "Категории" };

interface Props {
  open: boolean;
  onClose: () => void;
  values: Preferences;
  update: (patch: Partial<Preferences>) => void;
}

export function SearchSettings({ open, onClose, values, update }: Props) {
  const { mode, types } = values;
  const media = types.includes("Video") || types.includes("Short");

  return (
    <Modal open={open} onClose={onClose} title="Параметры поиска">
      <div className={styles.settings}>
        <fieldset>
          <legend>Режим поиска</legend>
          {(["auto", "custom"] as const).map(item => (
            <label key={item}>
              <input type="radio" name="search-mode" checked={mode === item}
                onChange={() => update({ mode: item })} />
              {item === "auto" ? "Автоматический подбор" : "Пользовательские настройки"}
            </label>
          ))}
        </fieldset>
        {mode === "auto" ? (
          <p>Поиск по всем типам контента. Veyra подберёт результаты по вашему запросу.</p>
        ) : (
          <>
            <fieldset>
              <legend>Типы контента</legend>
              <div className={styles.types}>
                {contentTypes.map(type => {
                  const checked = types.includes(type);
                  return (
                    <label key={type}>
                      <input type="checkbox" checked={checked} disabled={checked && types.length === 1}
                        onChange={() => update({ types: checked ? types.filter(t => t !== type) : [...types, type] })} />
                      {labels[type]}
                    </label>
                  );
                })}
              </div>
            </fieldset>
            <fieldset>
              <legend>Дополнительные параметры</legend>
              <p>Сохраняются на этом устройстве, но пока не влияют на выдачу. Дата и длительность относятся только к видео и Shorts.</p>
              {([
                ["scope", "Область поиска", scopes],
                ["period", "Дата публикации", periods],
                ["duration", "Длительность", durations],
              ] as const).map(([field, title, options]) => (
                <label key={field} className={styles.field}>
                  {title}
                  <select value={values[field]} disabled={field !== "scope" && !media}
                    onChange={event => update({ [field]: event.target.value })}>
                    {Object.entries(options).map(([key, text]) => <option key={key} value={key}>{text}</option>)}
                  </select>
                </label>
              ))}
            </fieldset>
          </>
        )}
        <button type="button" onClick={onClose}>Готово</button>
      </div>
    </Modal>
  );
}
