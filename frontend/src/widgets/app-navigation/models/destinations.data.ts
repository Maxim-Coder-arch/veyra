import { 
    Compass,
    Flame,
    House,
    Radio,
    Sparkles,
    UsersRound,
    Zap,
} from "lucide-react";

export const destinations = [
    { id: "home", label: "Главная", icon: House, href: "/" },
    { id: "popular", label: "В тренде", icon: Flame, href: "/tranding" },
    { id: "for-you", label: "Для вас", icon: Sparkles, href: "/for-you" },
    { id: "streams", label: "Стримы", icon: Radio, href: "/streams" },
    { id: "creators", label: "Авторы", icon: UsersRound, href: "/authors" },
    { id: "shorts", label: "Shorts", icon: Zap, href: "/shorts" },
    { id: "discover", label: "Открытия", icon: Compass, href: "/discover" },
] as const;