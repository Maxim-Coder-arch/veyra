import type { ReactNode } from "react";

export interface VideoSource {
  src: string;
  expiresAt?: number;
  preferences?: {
    language: string;
    initialVariantHeight: number | null;
    defaultSubtitlesEnabled: boolean;
  };
}

export type StreamFailure = "expired" | "segment-forbidden" | "native-network" | "unavailable" | "unsupported" | "playback";

export interface VideoPlayerProps {
  source?: VideoSource;
  continuityKey?: string;
  title: string;
  poster?: string | null;
  autoPlay?: boolean;
  initialMuted?: boolean;
  loading?: boolean;
  error?: string | null;
  onStreamFailure?: (failure: StreamFailure) => boolean;
  onRetry?: () => void;
  mini?: boolean;
  link?: string;
  miniControls?: ReactNode;
  onActivityChange?: (active: boolean) => void;
  onEnded?: () => void;
  onPlayingChange?: (playing: boolean) => void;
}

export interface Quality {
  height: number;
  url?: string;
}
