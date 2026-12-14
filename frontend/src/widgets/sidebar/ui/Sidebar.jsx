import Link from "next/link";

import styles from "./Sidebar.module.css";

const mainItems = [
  { label: "Главная", href: "/" },
  { label: "Shorts" },
  { label: "Подписки" },
];

const personalItems = [
  { label: "История" },
  { label: "Мои видео" },
  { label: "Настройки" },
];

function SidebarItem({
  label,
  href,
  active = false,
}) {
  if (href) {
    return (
      <Link
        href={href}
        className={`${styles.item} ${active ? styles.active : ""}`}
        aria-current={active ? "page" : undefined}
      >
        {label}
      </Link>
    );
  }

  return (
    <span className={styles.item} aria-disabled="true">
      {label}
    </span>
  );
}

export function Sidebar({ activeItem = "Главная" }) {
  return (
    <aside className={styles.sidebar} aria-label="Разделы платформы">
      <nav className={styles.nav}>
        {mainItems.map((item) => (
          <SidebarItem
            key={item.label}
            label={item.label}
            href={item.href}
            active={item.label === activeItem}
          />
        ))}

        <div className={styles.divider} />

        {personalItems.map((item) => (
          <SidebarItem key={item.label} label={item.label} />
        ))}
      </nav>
    </aside>
  );
}
