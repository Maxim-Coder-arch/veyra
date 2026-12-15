import { ComponentProps } from "react";

export type VideoLinkProps = Omit<ComponentProps<"a">, "onClick" | "href"> & { href?: string };

export interface FeedVideo {
  id: string;
  title: string;
  image: string;
  author: { id: string; name: string };
  duration: string;
  views?: string;
  vertical?: boolean;
}

export interface FeaturedVideoData extends FeedVideo {
  description: string;
}