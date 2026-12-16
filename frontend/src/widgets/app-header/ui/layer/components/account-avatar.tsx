"use client";

import type { AuthUser } from "@/shared/model/auth";
import { useAvatarUrl } from "@/shared/model/profile";
import { getInitials } from "@/shared/lib/user-initials";

import styles from "../../styles/app-header.module.scss";

interface AccountAvatarProps {
  user: AuthUser;
  className: string;
}

export function AccountAvatar({ user, className }: AccountAvatarProps) {
  const avatarSrc = useAvatarUrl(user.avatarUrl);

  return (
    <span aria-hidden="true" className={className}>
      {avatarSrc ? (
        <img alt="" className={styles["avatarImage"]} src={avatarSrc} />
      ) : (
        getInitials(user.displayName, user.username)
      )}
    </span>
  );
}
