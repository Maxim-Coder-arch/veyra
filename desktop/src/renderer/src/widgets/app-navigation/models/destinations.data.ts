import { 
    Compass, 
    Flame, 
    House, 
    UsersRound, 
    Zap
} from "lucide-react";

export const destinations = [
  { id: "home", label: "Главная", icon: House, href: "/" },
  { id: "popular", label: "В тренде", icon: Flame, href: "/tranding" },
  { id: "creators", label: "Авторы", icon: UsersRound, href: "/#creators" },
  { id: "shorts", label: "Shorts", icon: Zap, href: "/#shorts" },
  { id: "discover", label: "Открытия", icon: Compass, href: "/#discover" },
] as const;