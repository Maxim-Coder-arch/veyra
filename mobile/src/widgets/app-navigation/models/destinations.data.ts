import {
  Compass,
  Flame,
  House,
  UsersRound,
  Zap,
} from "lucide-react-native";

export const destinations = [
  { id: "home", label: "Главная", icon: House, href: "/", section: null },
  { id: "popular", label: "В тренде", icon: Flame, href: "/tranding", section: null },
  { id: "creators", label: "Авторы", icon: UsersRound, href: "/", section: "creators" },
  { id: "shorts", label: "Shorts", icon: Zap, href: "/", section: "shorts" },
  { id: "discover", label: "Открытия", icon: Compass, href: "/", section: "discover" },
] as const;

export type Destination = (typeof destinations)[number];
