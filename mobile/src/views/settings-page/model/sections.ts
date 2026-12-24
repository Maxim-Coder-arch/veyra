import { Bell, Fingerprint, Palette, Shield, UserRound, } from "lucide-react-native";

export const settingsSections = [
  {
    id: "profile",
    href: "/settings",
    label: "Профиль",
    description: "Имя, описание и фотография профиля.",
    icon: UserRound,
  },
  {
    id: "account",
    href: "/settings/account",
    label: "Аккаунт",
    description: "Почта, пароль и устройства, на которых выполнен вход.",
    icon: Fingerprint,
  },
  {
    id: "privacy",
    href: "/settings/privacy",
    label: "Приватность",
    description:
      "Как другие пользователи могут найти ваш профиль и что они увидят.",
    icon: Shield,
  },
  {
    id: "notifications",
    href: "/settings/notifications",
    label: "Уведомления",
    description: "Какие события отмечать и куда отправлять уведомления.",
    icon: Bell,
  },
  {
    id: "preferences",
    href: "/settings/preferences",
    label: "Предпочтения",
    description: "Оформление интерфейса и параметры просмотра.",
    icon: Palette,
  },
] as const;
