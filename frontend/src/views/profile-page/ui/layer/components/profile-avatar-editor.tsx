"use client";

import { useQuery } from "@tanstack/react-query";

import { channelOptions } from "@/entities/channel";
import { ChannelLink } from "@/shared/ui/channel-link";

import { motion } from "framer-motion";
import { Camera, Save, Trash2, X } from "lucide-react";
import { useRef } from "react";

import { useAppReducedMotion } from "@/shared/model/appearance";
import { motionDuration, motionEase } from "@/shared/config/motion";
import { getInitials } from "@/shared/lib/user-initials";
import type { UserProfile } from "@/shared/model/profile";

import { useProfileAvatar } from "../../../model/use-profile-avatar";

import styles from "../../styles/profile-page.module.scss";

export function ProfileAvatarEditor({ user, embedded = false }: { user: UserProfile; embedded?: boolean }) {
  const { data: channel } = useQuery(channelOptions(user.id));
  const Heading = embedded ? "h2" : "h1";
  const reducedMotion = useAppReducedMotion();
  const inputRef = useRef<HTMLInputElement>(null);
  const {
    avatarSrc, error, notice, pendingFile, isBusy, isUploading, isDeleting,
    handleFileChange, handleUpload, handleDelete, handleCancel,
  } = useProfileAvatar(user);

  return (
    <header className={styles["profileHeader"]}>
      <div className={styles["avatarRow"]}>
        <div className={styles["identity"]}>
          <ChannelLink channelId={channel?.id} className={styles["avatarFrame"]} label="Ваш канал">
            {avatarSrc ? (
              <motion.img
                alt="Аватар профиля"
                animate={{ opacity: 1 }}
                className={styles["avatarImage"]}
                initial={reducedMotion ? false : { opacity: 0 }}
                key={avatarSrc}
                src={avatarSrc}
                transition={{ duration: motionDuration.normal, ease: motionEase.out }}
              />
            ) : (
              <span aria-hidden="true">{getInitials(user.displayName, user.username)}</span>
            )}
          </ChannelLink>

          <div className={styles["identityText"]}>
            <p className={styles["profileLabel"]}>Мой профиль</p>
            <Heading><ChannelLink channelId={channel?.id}>{user.displayName || user.username}</ChannelLink></Heading>
            <p className={styles["handle"]}><ChannelLink channelId={channel?.id}>@{user.username}</ChannelLink></p>
          </div>
        </div>

        <div className={styles["avatarControls"]}>
          <div className={styles["avatarActions"]}>
            <input
              accept="image/jpeg,image/png,image/webp"
              hidden
              disabled={isBusy}
              onChange={handleFileChange}
              ref={inputRef}
              type="file"
            />
            <button
              className={styles["secondaryButton"]}
              disabled={isBusy}
              onClick={() => inputRef.current?.click()}
              type="button"
            >
              <Camera aria-hidden="true" />
              {pendingFile ? "Выбрать другое" : "Изменить фото"}
            </button>

            {pendingFile && (
              <>
                <button
                  aria-busy={isUploading}
                  className={styles["primaryButton"]}
                  disabled={isBusy}
                  onClick={handleUpload}
                  type="button"
                >
                  <Save aria-hidden="true" />
                  {isUploading ? "Сохраняем…" : "Сохранить аватар"}
                </button>
                <button
                  className={styles["secondaryButton"]}
                  disabled={isBusy}
                  onClick={handleCancel}
                  type="button"
                >
                  <X aria-hidden="true" />
                  Отмена
                </button>
              </>
            )}

            {!pendingFile && user.avatarUrl && (
              <button
                aria-busy={isDeleting}
                className={styles["dangerButton"]}
                disabled={isBusy}
                onClick={handleDelete}
                type="button"
              >
                <Trash2 aria-hidden="true" />
                {isDeleting ? "Удаляем…" : "Удалить аватар"}
              </button>
            )}
          </div>

          <p className={styles["hint"]}>
            {pendingFile ? pendingFile.name : "JPEG, PNG или WebP · до 3 МБ"}
          </p>
        </div>
      </div>

      {error && (
        <p className={`${styles["notice"]} ${styles["error"]}`} role="alert">
          {error}
        </p>
      )}
      {notice && (
        <p className={`${styles["notice"]} ${styles["success"]}`} role="status">
          {notice}
        </p>
      )}
    </header>
  );
}
