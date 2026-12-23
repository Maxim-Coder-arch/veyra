import { motion } from "framer-motion";
import { Check, PencilLine } from "lucide-react";
import { useEffect, useRef, useState, type FormEvent } from "react";

import { motionDuration, motionEase, motionOffset } from "@/shared/config/motion";
import { useAppReducedMotion } from "@/shared/model/appearance";
import type { UserProfile } from "@/shared/model/profile";

import type { useProfileDetails } from "../../../model/use-profile-details";
import styles from "../../styles/profile-workspace.module.scss";
import { ProfileFields } from "./profile-fields";

export function ProfilePersonalDetails({ profile, details, saving }: {
  profile: UserProfile;
  details: ReturnType<typeof useProfileDetails>;
  saving: boolean;
}) {
  const [editing, setEditing] = useState(false);
  const reducedMotion = useAppReducedMotion();
  const firstInput = useRef<HTMLInputElement>(null);
  const editButton = useRef<HTMLButtonElement>(null);
  const restoreFocus = useRef(false);

  useEffect(() => {
    if (editing) firstInput.current?.focus();
    else if (restoreFocus.current) editButton.current?.focus();
  }, [editing]);

  function startEditing() {
    details.reset();
    restoreFocus.current = true;
    setEditing(true);
  }

  function cancelEditing() {
    if (saving || (details.isDirty && !window.confirm("Отменить несохранённые изменения профиля?"))) return;
    details.reset();
    setEditing(false);
  }

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!saving && await details.save()) setEditing(false);
  }

  return (
    <section aria-labelledby="profile-info-heading" className={styles.section}>
      <div className={styles.sectionHeading}>
        <h2 id="profile-info-heading">Личные данные</h2>
        {!editing && (
          <button className={styles.secondaryButton} disabled={saving} onClick={startEditing}
            ref={editButton} type="button">
            <PencilLine aria-hidden="true" /> Редактировать
          </button>
        )}
      </div>

      {editing ? (
        <motion.form aria-busy={details.isSaving} className={styles.editor} noValidate onKeyDown={(event) => {
          if (event.key === "Escape") {
            event.preventDefault();
            cancelEditing();
          }
        }} onSubmit={submit}
          animate={{ opacity: 1, y: 0 }}
          initial={reducedMotion ? false : { opacity: 0, y: motionOffset.xs }}
          transition={{ duration: motionDuration.fast, ease: motionEase.out }}>
          <ProfileFields displayNameRef={firstInput} form={details.form}
            invalidField={details.formError?.field} readOnly={saving} updateField={details.updateField} />
          {details.formError && (
            <p className={styles.error} id="profile-details-error" role="alert">{details.formError.message}</p>
          )}
          <div className={styles.actions}>
            <button className={styles.secondaryButton} disabled={saving} onClick={cancelEditing} type="button">
              Отмена
            </button>
            <button className={styles.primaryButton} disabled={saving || !details.isDirty} type="submit">
              {details.isSaving ? "Сохраняем…" : "Сохранить изменения"}
            </button>
          </div>
        </motion.form>
      ) : (
        <dl className={styles.values}>
          <div><dt>Отображаемое имя</dt><dd>{profile.displayName || profile.username}</dd></div>
          <div><dt>Имя пользователя</dt><dd>@{profile.username}</dd></div>
          <div>
            <dt>Описание</dt>
            <dd className={styles.description} data-empty={!profile.description || undefined}>
              {profile.description || "Описание не добавлено"}
            </dd>
          </div>
        </dl>
      )}

      {details.formNotice && (
        <p className={styles.success} role="status"><Check aria-hidden="true" />{details.formNotice}</p>
      )}
    </section>
  );
}
