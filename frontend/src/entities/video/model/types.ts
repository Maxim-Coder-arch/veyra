import { ComponentProps } from "react";

export type VideoLinkProps = Omit<ComponentProps<"a">, "onClick" | "href"> & { href: string };

export interface FeedVideo {
  id: string;
  title: string;
  image: string;
  author: { id: string; name: string };
  duration: string;
  views?: string;
  vertical?: boolean;
  src?: string;
  description?: string;
}

export interface FeaturedVideoData extends FeedVideo {
  description: string;
}

export type TrendingTopicId = "travel" | "city" | "nature" | "afterglow";

export type TrendingTopicFilter = "all" | TrendingTopicId;

export interface TrendingTopic {
  id: TrendingTopicFilter;
  label: string;
}

export interface TrendingVideo extends FeedVideo {
  topic: TrendingTopicId;
  viewsCount: number;
  author: FeedVideo["author"] & { avatar: string };
}