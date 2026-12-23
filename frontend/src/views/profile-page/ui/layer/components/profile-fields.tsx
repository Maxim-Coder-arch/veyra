import type { Ref } from "react";

import type { useProfileDetails } from "../../../model/use-profile-details";
import styles from "../../styles/profile-page.module.scss";

type FieldsProps = Pick<ReturnType<typeof useProfileDetails>, "form" | "updateField"> & {
  readOnly: boolean;
  displayNameRef?: Ref<HTMLInputElement>;
};

export function ProfileFields({ form, updateField, readOnly, displayNameRef }: FieldsProps) {
  return (
    <div className={styles["fields"]}>
      <div className={styles["field"]}>
        <label htmlFor="profile-display-name">Отображаемое имя</label>
        <input
          aria-describedby="profile-name-hint"
          autoComplete="name"
          className={styles["input"]}
          id="profile-display-name"
            ref={displayNameRef}
          maxLength={50}
          name="displayName"
          onChange={updateField}
          readOnly={readOnly}
          placeholder="Как вас называть"
          type="text"
          value={form.displayName}
        />
        <p className={styles["hint"]} id="profile-name-hint">
          До 50 символов.
        </p>
      </div>

      <div className={styles["field"]}>
        <label htmlFor="profile-username">Имя пользователя</label>
        <input
          aria-describedby="profile-username-hint"
          autoCapitalize="none"
          autoComplete="username"
          className={styles["input"]}
          id="profile-username"
          maxLength={30}
          name="username"
          onChange={updateField}
          readOnly={readOnly}
          placeholder="username"
          spellCheck={false}
          type="text"
          value={form.username}
        />
        <p className={styles["hint"]} id="profile-username-hint">
          От 3 до 30 символов. Уникально без учёта регистра.
        </p>
      </div>

      <div className={`${styles["field"]} ${styles["fieldFull"]}`}>
        <label htmlFor="profile-description">Описание</label>
        <textarea
          aria-describedby="profile-description-length"
          className={styles["textarea"]}
          id="profile-description"
          maxLength={500}
          name="description"
          onChange={updateField}
          readOnly={readOnly}
          placeholder="Расскажите о себе"
          rows={4}
          value={form.description}
        />
        <span className={styles["counter"]} id="profile-description-length">{form.description.length} / 500</span>
      </div>
    </div>
  );
}
