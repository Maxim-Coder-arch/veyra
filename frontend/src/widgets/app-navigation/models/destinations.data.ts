import { 
    Compass,
    Flame,
    House,
    Radio,
    LibraryBig,
    UsersRound,
    Zap,
} from "lucide-react";

export const destinations = [
    { id: "home", label: "Главная", icon: House, href: "/" },
    { id: "popular", label: "В тренде", icon: Flame, href: "/tranding" },
    { id: "for-you", label: "Ваша библиотека", icon: LibraryBig, href: "/for-you" },
    { id: "streams", label: "Стримы", icon: Radio, href: "/streams" },
    { id: "creators", label: "Авторы", icon: UsersRound, href: "/authors" },
    { id: "shorts", label: "Shorts", icon: Zap, href: "/shorts" },
    { id: "discover", label: "Открытия", icon: Compass, href: "/discover" },
] as const;