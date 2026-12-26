import { Clapperboard, Flame, Heart, History, House, LibraryBig, Layers3, Sparkles, TrendingUp, UsersRound, Video, Zap, type LucideIcon } from "lucide-react";

import { VIDEO_FEED_PATH } from "@/shared/config/navigation";
import {
  isTrendingType, trendingPath, trendingSections, type TrendingPeriod,
} from "@/shared/config/navigation/trending";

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

const trendingIcons = { videos: Clapperboard, shorts: Zap, authors: UsersRound, categories: Layers3 };

export function trendingDestination(period?: TrendingPeriod): NavigationGroup {
  return {
    id: "trending", label: "В тренде", href: trendingPath(undefined, period), icon: Flame,
    children: Object.keys(trendingSections).filter(isTrendingType).map((type) => ({
      id: `trending-${type}`, label: trendingSections[type].label, href: trendingPath(type, period),
      icon: trendingIcons[type],
    })),
  };
}

export const destinations: NavigationGroup[] = [
  {
    id: "home", label: "Главная", href: "/", icon: House,
    children: [
      { id: "shorts", label: "Shorts", href: "/shorts", icon: Zap },
      { id: "personalized", label: "Для вас", href: VIDEO_FEED_PATH, icon: Sparkles, audience: "member" },
      { id: "popular", label: "Популярное", href: VIDEO_FEED_PATH, icon: TrendingUp, audience: "guest" },
    ],
  },
  trendingDestination(),
  { id: "authors", label: "Авторы", href: "/authors", icon: UsersRound },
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
