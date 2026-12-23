import { motion } from "framer-motion";
import { Camera, Trash2 } from "lucide-react";
import { useRef } from "react";

import { motionDuration, motionEase } from "@/shared/config/motion";
import { getInitials } from "@/shared/lib/user-initials";
import { useAppReducedMotion } from "@/shared/model/appearance";
import type { UserProfile } from "@/shared/model/profile";

import type { useProfileAvatar } from "../../../model/use-profile-avatar";
import styles from "../../styles/profile-workspace.module.scss";

export function ProfileIdentity({ profile, avatar, saving }: {
  profile: UserProfile;
  avatar: ReturnType<typeof useProfileAvatar>;
  saving: boolean;
}) {
  const reducedMotion = useAppReducedMotion();
  const fileInput = useRef<HTMLInputElement>(null);
  const avatarButton = useRef<HTMLButtonElement>(null);
  const changeLabel = avatar.pendingFile ? "Выбрать другое фото" : "Изменить фото профиля";
  const name = profile.displayName || profile.username;

  function cancelPreview() {
    avatar.handleCancel();
    avatarButton.current?.focus();
  }

  return (
    <header className={styles.hero}>
      <div className={styles.heroTop}>
        <input accept="image/jpeg,image/png,image/webp" disabled={saving} hidden
          onChange={avatar.handleFileChange} ref={fileInput} type="file" />
        <button aria-label={changeLabel} className={styles.avatarButton} disabled={saving}
          onClick={() => fileInput.current?.click()} ref={avatarButton} type="button">
          <span aria-hidden="true" className={styles.avatarPhoto}>
            {avatar.avatarSrc
              ? <motion.img alt="" animate={{ opacity: 1 }} initial={reducedMotion ? false : { opacity: 0 }}
                key={avatar.avatarSrc} src={avatar.avatarSrc}
                transition={{ duration: motionDuration.fast, ease: motionEase.out }} />
              : <span>{getInitials(name, profile.username)}</span>}
            <span className={styles.avatarScrim}><Camera /></span>
          </span>
          <span aria-hidden="true" className={styles.cameraBadge}><Camera /></span>
        </button>

        <div className={styles.identity}>
          <p className={styles.eyebrow}>Мой профиль</p>
          <h1>{name}</h1>
          <p className={styles.handle}>@{profile.username}</p>
          {profile.description && <p className={styles.bio}>{profile.description}</p>}
        </div>
      </div>

      {(avatar.pendingFile || profile.avatarUrl) && (
        <div className={styles.photoActions}>
          {avatar.pendingFile ? (
            <>
              <div className={styles.previewLabel}>
                <span>Предпросмотр фото</span>
                <span className={styles.fileName}>{avatar.pendingFile.name}</span>
              </div>
              <div className={styles.actions}>
                <button className={styles.secondaryButton} disabled={saving} onClick={cancelPreview} type="button">
                  Отмена
                </button>
                <button aria-busy={avatar.isUploading} className={styles.primaryButton} disabled={saving}
                  onClick={() => void avatar.handleUpload()} type="button">
                  {avatar.isUploading ? "Загрузка…" : "Сохранить фото"}
                </button>
              </div>
            </>
          ) : (
            <button aria-busy={avatar.isDeleting} className={styles.textButton} disabled={saving} onClick={() => {
              if (window.confirm("Удалить фото профиля?")) void avatar.handleDelete();
            }} type="button">
              <Trash2 aria-hidden="true" />
              {avatar.isDeleting ? "Удаляем…" : "Удалить фото"}
            </button>
          )}
        </div>
      )}
      {avatar.error && <p className={styles.error} role="alert">{avatar.error}</p>}
      {avatar.notice && <p className={styles.success} role="status">{avatar.notice}</p>}
    </header>
  );
}
