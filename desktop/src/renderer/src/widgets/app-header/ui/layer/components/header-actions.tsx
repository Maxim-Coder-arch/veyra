
import { Link } from "@/shared/ui/link";

import { Bell } from "lucide-react";

import { useCurrentUser } from "@/shared/model/auth";

import { AccountPopover } from "./account-popover";

import styles from "../../styles/app-header.module.scss";

export const HeaderActions = () => {
  const { data: user, isPending } = useCurrentUser();

  return (
    <div className={styles["actions"]}>
      {user && (
        <Link
          aria-label="Уведомления"
          className={styles["actionIcon"]}
          href="/notifications"
        >
          <Bell aria-hidden="true" />
        </Link>
      )}

      <span aria-hidden="true" className={styles["divider"]} />

      {isPending ? (
        <span aria-hidden="true" className={styles["authPlaceholder"]} />
      ) : user ? (
        <AccountPopover user={user} />
      ) : (
        <>
          <Link className={styles["register"]} href="/auth/register">
            Зарегистрироваться
          </Link>

          <Link className={styles["login"]} href="/auth/login">
            Войти
          </Link>
        </>
      )}
    </div>
  );
};
