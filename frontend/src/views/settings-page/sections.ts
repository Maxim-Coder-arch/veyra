import { Bell, Fingerprint, LayoutGrid, Palette, Shield } from "lucide-react";

export const settingsOverview = {
  id: "overview", href: "/settings", label: "Обзор", icon: LayoutGrid,
  description: "Управляйте аккаунтом Veyra и настройте приложение под себя.",
} as const;

export const settingsSections = [
  { id: "account", href: "/settings/account", label: "Аккаунт", description: "Почта, пароль и устройства, на которых выполнен вход.", icon: Fingerprint },
  { id: "privacy", href: "/settings/privacy", label: "Приватность", description: "Кто видит ваш профиль и вашу активность.", icon: Shield },
  { id: "notifications", href: "/settings/notifications", label: "Уведомления", description: "Какие события отслеживать и где получать уведомления.", icon: Bell },
  { id: "preferences", href: "/settings/preferences", label: "Предпочтения", description: "Оформление Veyra и параметры воспроизведения.", icon: Palette },
] as const;
