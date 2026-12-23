"use client";

import { motion } from "framer-motion";
import { Check, Save } from "lucide-react";

import { useAppReducedMotion } from "@/shared/model/appearance";
import { motionDuration, motionEase } from "@/shared/config/motion";
import type { UserProfile } from "@/shared/model/profile";

import { useProfileDetails } from "../../../model/use-profile-details";

import styles from "../../styles/profile-page.module.scss";

export function ProfileDetailsForm({ profile }: { profile: UserProfile }) {
  const { form, formError, formNotice, isDirty, isSaving, updateField, handleSubmit } = useProfileDetails(profile);
  const reducedMotion = useAppReducedMotion();

  return (
    <section aria-labelledby="profile-info-heading" className={styles["card"]}>
      <header className={styles["sectionHeading"]}>
        <h2 id="profile-info-heading">Личные данные</h2>
        <p>Эта информация отображается в профиле и на канале.</p>
      </header>

      <form aria-busy={isSaving} className={styles["form"]} noValidate onSubmit={handleSubmit}>
        <div className={styles["fields"]}>
          <div className={styles["field"]}>
            <label htmlFor="profile-display-name">Отображаемое имя</label>
            <input
              aria-describedby="profile-name-hint"
              autoComplete="name"
              className={styles["input"]}
              id="profile-display-name"
              maxLength={50}
              name="displayName"
              onChange={updateField}
              readOnly={isSaving}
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
              readOnly={isSaving}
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
              readOnly={isSaving}
              placeholder="Расскажите о себе"
              rows={4}
              value={form.description}
            />
            <span className={styles["counter"]} id="profile-description-length">{form.description.length} / 500</span>
          </div>
        </div>

        <div className={styles["formFooter"]}>
          <div className={styles["formNotice"]}>
            {formError && (
              <p className={`${styles["notice"]} ${styles["error"]}`} role="alert">
                {formError}
              </p>
            )}
            {formNotice && (
              <motion.p
                animate={{ opacity: 1 }}
                className={`${styles["notice"]} ${styles["success"]}`}
                initial={reducedMotion ? false : { opacity: 0 }}
                role="status"
                transition={{ duration: motionDuration.fast, ease: motionEase.out }}
              >
                <Check aria-hidden="true" />
                {formNotice}
              </motion.p>
            )}
          </div>

          <button
            aria-busy={isSaving}
            className={styles["primaryButton"]}
            disabled={!isDirty || isSaving}
            type="submit"
          >
            <Save aria-hidden="true" />
            {isSaving ? "Сохраняем…" : "Сохранить изменения"}
          </button>
        </div>
      </form>
    </section>
  );
}
