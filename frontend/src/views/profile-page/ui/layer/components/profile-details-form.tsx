"use client";

import { motion } from "framer-motion";
import { Check, Save } from "lucide-react";

import { useAppReducedMotion } from "@/shared/model/appearance";
import { motionDuration, motionEase } from "@/shared/config/motion";
import type { UserProfile } from "@/shared/model/profile";

import { useProfileDetails } from "../../../model/use-profile-details";

import styles from "../../styles/profile-page.module.scss";
import { ProfileFields } from "./profile-fields";

export function ProfileDetailsForm({ profile }: { profile: UserProfile }) {
  const { form, formError, formNotice, isDirty, isSaving, updateField, save } = useProfileDetails(profile);
  const reducedMotion = useAppReducedMotion();

  return (
    <section aria-labelledby="profile-info-heading" className={styles["card"]}>
      <header className={styles["sectionHeading"]}>
        <h2 id="profile-info-heading">Личные данные</h2>
        <p>Эта информация отображается в профиле и на канале.</p>
      </header>

      <form aria-busy={isSaving} className={styles["form"]} noValidate onSubmit={(event) => {
        event.preventDefault();
        void save();
      }}>
        <ProfileFields form={form} readOnly={isSaving} updateField={updateField} />

        <div className={styles["formFooter"]}>
          <div className={styles["formNotice"]}>
            {formError && (
              <p className={`${styles["notice"]} ${styles["error"]}`} role="alert">
                {formError.message}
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
