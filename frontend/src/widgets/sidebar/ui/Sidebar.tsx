import Link from "next/link";

import styles from "./Sidebar.module.css";

type SidebarLink = {
  label: string;
  href?: string;
};

const mainItems: SidebarLink[] = [
  { label: "Главная", href: "/" },
  { label: "Shorts" },
  { label: "Подписки" },
];

const personalItems: SidebarLink[] = [
  { label: "История" },
  { label: "Мои видео" },
  { label: "Настройки" },
];

function SidebarItem({
  label,
  href,
  active = false,
}: {
  label: string;
  href?: string;
  active?: boolean;
}) {
  if (href) {
    return (
      <Link
        href={href}
        className={`${styles["item"]} ${active ? styles["active"] : ""}`}
        aria-current={active ? "page" : undefined}
      >
        {label}
      </Link>
    );
  }

  return (
    <span className={styles["item"]} aria-disabled="true">
      {label}
    </span>
  );
}

type SidebarProps = {
  activeItem?: string;
};

export function Sidebar({ activeItem = "Главная" }: SidebarProps) {
  return (
    <aside className={styles["sidebar"]} aria-label="Разделы платформы">
      <nav className={styles["nav"]}>
        {mainItems.map((item) => (
          <SidebarItem
            key={item.label}
            label={item.label}
            href={item.href}
            active={item.label === activeItem}
          />
        ))}

        <div className={styles["divider"]} />

        {personalItems.map((item) => (
          <SidebarItem key={item.label} label={item.label} />
        ))}
      </nav>
    </aside>
  );
}
