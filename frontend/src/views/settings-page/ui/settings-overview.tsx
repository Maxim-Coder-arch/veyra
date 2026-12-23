import { ArrowDownRight, ArrowUpRight, UserRound } from "lucide-react";
import Link from "next/link";

import { settingsSections } from "../sections";
import styles from "./settings.module.scss";

export function SettingsOverview() {
  return (
    <>
      <ul className={styles.directory}>
        {settingsSections.map(({ href, label, description, icon: Icon }) => (
          <li key={href}>
            <Link className={styles.directoryLink} href={href}>
              <Icon aria-hidden="true" className={styles.directoryIcon} />
              <span><strong>{label}</strong><small>{description}</small></span>
              <ArrowDownRight aria-hidden="true" />
            </Link>
          </li>
        ))}
      </ul>
      <Link className={styles.profileLink} href="/profile">
        <UserRound aria-hidden="true" />
        <span><strong>Личный профиль</strong><small>Изменить имя, описание или фотографию</small></span>
        <ArrowUpRight aria-hidden="true" />
      </Link>
    </>
  );
}
