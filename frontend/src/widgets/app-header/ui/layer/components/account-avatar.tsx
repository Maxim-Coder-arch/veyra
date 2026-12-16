import type { AuthUser } from "@/shared/model/auth";

import { getInitials } from "../../../helpers/user-initials";

import styles from "../../styles/app-header.module.scss";

interface AccountAvatarProps {
  user: AuthUser;
  className: string;
}

export function AccountAvatar({ user, className }: AccountAvatarProps) {
  return (
    <span aria-hidden="true" className={className}>
      {user.avatarUrl ? (
        <img alt="" className={styles["avatarImage"]} src={user.avatarUrl} />
      ) : (
        getInitials(user.displayName, user.username)
      )}
    </span>
  );
}
