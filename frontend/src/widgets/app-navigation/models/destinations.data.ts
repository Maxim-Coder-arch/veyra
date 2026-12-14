import { 
    Compass, 
    Flame, 
    House, 
    UsersRound, 
    Zap
} from "lucide-react";

export const destinations = [
  { id: "home", label: "Главная", icon: House },
  { id: "popular", label: "В тренде", icon: Flame },
  { id: "creators", label: "Авторы", icon: UsersRound },
  { id: "shorts", label: "Shorts", icon: Zap },
  { id: "discover", label: "Открытия", icon: Compass },
] as const;