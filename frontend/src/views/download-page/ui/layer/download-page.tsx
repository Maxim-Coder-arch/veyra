import { Apple, ChevronDown, Download, Laptop, Layers, Monitor, Smartphone,} from "lucide-react";
import Image from "next/image";
import Link from "next/link";

import styles from "../styles/download-page.module.scss";

const platforms = [
  {
    id: "windows",
    name: "Windows",
    meta: "10 и 11",
    description: "Лента, поиск и просмотр без браузера.",
    icon: Monitor,
    downloads: [
      {
        label: "Скачать",
        ariaLabel: "Скачать Veyra для Windows",
        href: "/downloads/veyra-windows.exe",
      },
    ],
  },
  {
    id: "mac-linux",
    name: "Mac/Linux",
    meta: "macOS и Linux",
    description: "Клиент для macOS и Linux.",
    icon: Laptop,
    downloads: [
      {
        label: "macOS",
        ariaLabel: "Скачать Veyra для macOS",
        href: "/downloads/veyra-macos.dmg",
      },
      {
        label: "Linux",
        ariaLabel: "Скачать Veyra для Linux",
        href: "/downloads/veyra-linux.AppImage",
      },
    ],
  },
  {
    id: "android",
    name: "Android",
    meta: "8.0 и новее",
    description: "Лента, Shorts и подписки в кармане.",
    icon: Smartphone,
    downloads: [
      {
        label: "Скачать",
        ariaLabel: "Скачать Veyra для Android",
        href: "/downloads/veyra-android.apk",
      },
    ],
  },
  {
    id: "apple",
    name: "Apple",
    meta: "iPhone и iPad",
    description: "Приложение для iPhone и iPad.",
    icon: Apple,
    downloads: [
      {
        label: "Скачать",
        ariaLabel: "Скачать Veyra для iOS",
        href: "/downloads/veyra-ios",
      },
    ],
  },
];

export function DownloadPage() {
  return (
    <div className={styles["page"]}>
      <section aria-labelledby="download-title" className={styles["hero"]}>
        <div aria-hidden="true" className={styles["heroMedia"]}>
          <Image
            alt=""
            className={styles["heroImage"]}
            fill
            priority
            sizes="100vw"
            src="/media/above-the-clouds.webp"
          />
        </div>

        <div className={styles["heroContent"]}>
          <p className={styles["kicker"]}>Приложения Veyra</p>

          <h1 className={styles["title"]} id="download-title">
            Veyra на любом экране
          </h1>

          <p className={styles["lead"]}>
            Смотри, публикуй и управляй каналом с любого устройства. Один
            аккаунт — для всех платформ.
          </p>
        </div>
      </section>

      <section
        aria-labelledby="platforms-title"
        className={styles["platformsSection"]}
      >
        <header className={styles["sectionHead"]}>
          <h2 className={styles["sectionTitle"]} id="platforms-title">
            Выбери свою платформу
          </h2>

          <p className={styles["sectionText"]}>
            Установи приложение Veyra для своей системы — лента, подписки и
            черновики будут под рукой.
          </p>
        </header>

        <ul className={styles["platforms"]}>
          {platforms.map((platform) => {
            const Icon = platform.icon;

            return (
              <li key={platform.id}>
                <article className={styles["platform"]}>
                  <div className={styles["platformFace"]}>
                    <div className={styles["platformTop"]}>
                      <span className={styles["platformIcon"]}>
                        <Icon aria-hidden="true" />
                      </span>

                      <span
                        aria-hidden="true"
                        className={styles["platformHint"]}
                      >
                        <ChevronDown />
                      </span>
                    </div>

                    <div className={styles["platformHeading"]}>
                      <h3 className={styles["platformName"]}>
                        {platform.name}
                      </h3>

                      <span className={styles["platformMeta"]}>
                        {platform.meta}
                      </span>
                    </div>
                  </div>

                  <div className={styles["platformDetails"]}>
                    <div className={styles["platformDetailsInner"]}>
                      <div className={styles["platformDetailsContent"]}>
                        <p className={styles["platformText"]}>
                          {platform.description}
                        </p>

                        <div className={styles["downloads"]}>
                          {platform.downloads.map((download) => (
                            <Link
                              aria-label={download.ariaLabel}
                              className={styles["downloadLink"]}
                              href={download.href}
                              key={download.href}
                            >
                              <Download aria-hidden="true" />
                              {download.label}
                            </Link>
                          ))}
                        </div>
                      </div>
                    </div>
                  </div>
                </article>
              </li>
            );
          })}
        </ul>
      </section>

      <aside className={styles["accountNote"]}>
        <span className={styles["accountIcon"]}>
          <Layers aria-hidden="true" />
        </span>

        <div className={styles["accountCopy"]}>
          <h2 className={styles["accountTitle"]}>
            Один аккаунт — все устройства
          </h2>
          <p className={styles["accountText"]}>
            Подписки, история и черновики синхронизируются между веб-версией,
            мобильным приложением и настольными клиентами.
          </p>
        </div>
      </aside>
    </div>
  );
}
