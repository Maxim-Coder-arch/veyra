"use client";

import { motion } from "framer-motion";
import Link from "next/link";
import type { PointerEventHandler, ReactNode, Ref } from "react";

import { motionDuration, motionEase, motionOffset } from "@/shared/config/motion";
import { useAppReducedMotion } from "@/shared/model/appearance/use-app-reduced-motion";

import type { VideoCardDto } from "../../model/video-card";
import styles from "../styles/discovery-card.module.scss";

export interface DiscoveryCardProps {
  video: Pick<VideoCardDto,
    "videoId" | "title" | "thumbnailUrl" | "viewsCount" | "authorName" | "channelName" |
    "authorAvatarUrl" | "channelAvatarUrl"
  > & Partial<Pick<VideoCardDto, "durationSeconds" | "publishedAt" | "channelId">>;
  cardRef?: Ref<HTMLElement>;
  onActivate?: () => void;
  quiet?: boolean;
  preview?: {
    content: ReactNode;
    onPointerEnter: PointerEventHandler<HTMLDivElement>;
    onPointerLeave: PointerEventHandler<HTMLDivElement>;
  };
}

const tints = ["cyan", "violet", "emerald", "ember"];

export function DiscoveryCardFrame({ video, cardRef, quiet = false, children, className }: DiscoveryCardProps & {
  children: ReactNode;
  className?: string;
}) {
  const reducedMotion = useAppReducedMotion();
  const seed = Array.from(video.videoId).reduce((sum, character) => sum + character.charCodeAt(0), 0);
  const transition = { duration: reducedMotion ? 0 : motionDuration.normal, ease: motionEase.out };

  return (
    <motion.article
      className={className ? `${styles.card} ${className}` : styles.card}
      data-tint={tints[seed % tints.length]}
      initial={false}
      ref={cardRef}
      transition={transition}
      variants={{ resting: { y: 0 }, hovered: { y: reducedMotion ? 0 : -motionOffset.xs } }}
      animate="resting"
      whileHover={quiet ? undefined : "hovered"}
    >
      {!quiet && <motion.div
        aria-hidden="true"
        className={styles.glow}
        transition={transition}
        variants={{ resting: { opacity: 0 }, hovered: { opacity: 1 } }}
      />}
      {children}
    </motion.article>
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
