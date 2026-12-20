import { Flame, Heart, History, House, LibraryBig, Sparkles, TrendingUp, UsersRound, Video, Zap, type LucideIcon } from "lucide-react";

import { HOME_VIDEOS_SECTION_ID } from "@/shared/config/navigation";

export interface NavigationDestination {
  id: string;
  label: string;
  href: string;
  icon: LucideIcon;
}

interface NavigationChild extends NavigationDestination {
  audience?: "guest" | "member";
}

export interface NavigationGroup extends NavigationDestination {
  children?: NavigationChild[];
}

const homeVideos = `/#${HOME_VIDEOS_SECTION_ID}`;

export const destinations: NavigationGroup[] = [
  {
    id: "home", label: "Главная", href: "/", icon: House,
    children: [
      { id: "shorts", label: "Shorts", href: "/shorts", icon: Zap },
      { id: "personalized", label: "Для вас", href: homeVideos, icon: Sparkles, audience: "member" },
      { id: "popular", label: "Популярное", href: homeVideos, icon: TrendingUp, audience: "guest" },
    ],
  },
  { id: "trending", label: "В тренде", href: "/tranding", icon: Flame },
  {
    id: "library", label: "Ваша библиотека", href: "/for-you", icon: LibraryBig,
    children: [
      { id: "history", label: "История просмотров", href: "/for-you/history", icon: History },
      { id: "liked", label: "Понравившиеся", href: "/for-you/liked", icon: Heart },
      { id: "subscriptions", label: "Подписки", href: "/for-you/subscriptions", icon: UsersRound },
      { id: "uploads", label: "Ваши видео", href: "/for-you/uploads", icon: Video },
    ],
  },
];
