import { Laptop, PanelsTopLeft, Smartphone, TabletSmartphone, Terminal, type LucideIcon } from "lucide-react";

export interface DownloadPlatform {
  name: string;
  details: string;
  icon: LucideIcon;
  href?: string;
}

interface PlatformGroup {
  id: "desktop" | "mobile";
  title: string;
  platforms: readonly DownloadPlatform[];
}

export const platformGroups: readonly PlatformGroup[] = [
  {
    id: "desktop",
    title: "Компьютеры",
    platforms: [
      { name: "Windows", details: "Windows 10 и 11", icon: PanelsTopLeft },
      { name: "macOS", details: "Образ DMG", icon: Laptop },
      { name: "Linux", details: "Пакет AppImage", icon: Terminal },
    ],
  },
  {
    id: "mobile",
    title: "Телефоны и планшеты",
    platforms: [
      { name: "Android", details: "Версия 8.0 и новее", icon: Smartphone },
      { name: "iOS", details: "iPhone и iPad", icon: TabletSmartphone },
    ],
  },
];
