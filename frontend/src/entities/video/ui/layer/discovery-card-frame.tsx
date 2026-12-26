"use client";

import Link from "next/link";
import type { PointerEventHandler, ReactNode, Ref } from "react";

import type { VideoCardDto } from "../../model/video-card";
import styles from "../styles/discovery-card.module.scss";
import { videoCardHover } from "./video-card-hover";

export interface DiscoveryCardProps {
  video: Pick<VideoCardDto,
    "videoId" | "title" | "thumbnailUrl" | "viewsCount" | "channelName" | "channelAvatarUrl"
  > & Partial<Pick<VideoCardDto, "durationSeconds" | "publishedAt" | "channelId">>;
  cardRef?: Ref<HTMLElement>;
  onActivate?: () => void;
  preview?: {
    content: ReactNode;
    onPointerEnter: PointerEventHandler<HTMLDivElement>;
    onPointerLeave: PointerEventHandler<HTMLDivElement>;
  };
}

export function DiscoveryCardFrame({ video, cardRef, children, className }: DiscoveryCardProps & {
  children: ReactNode;
  className?: string;
}) {
  return (
    <article {...videoCardHover(video.videoId, className)} ref={cardRef}>
      {children}
    </article>
  );
}

export function DiscoveryPlaybackLink({ href, onActivate, children, className, label, tabIndex }: {
  href: string;
  onActivate?: () => void;
  children?: ReactNode;
  className?: string;
  label?: string;
  tabIndex?: number;
}) {
  return (
    <Link aria-label={label} className={className ?? styles.link} href={href} tabIndex={tabIndex}
      onAuxClick={(event) => { if (event.button === 1) onActivate?.(); }}
      onClick={onActivate} prefetch={false}>
      {children}
    </Link>
  );
}

export function CardImage({ src }: { src: string | null }) {
  return src && (
    <img alt="" decoding="async" key={src} loading="lazy"
      onError={(event) => { event.currentTarget.hidden = true; }} src={src} />
  );
}
