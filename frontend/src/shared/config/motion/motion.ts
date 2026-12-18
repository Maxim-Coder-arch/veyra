export const motionDuration = {
  instant: 0.08,
  fast: 0.15,
  normal: 0.25,
  medium: 0.35,
  slow: 0.5,
  slower: 0.7,
  ambient: 1.2,
} as const;

export const motionEase = {
  standard: [0.2, 0, 0, 1],
  in: [0.4, 0, 1, 1],
  out: [0, 0, 0.2, 1],
  inOut: [0.4, 0, 0.2, 1],
  smooth: [0.22, 1, 0.36, 1],
} as const;

export const motionOffset = {
  xs: 4,
  sm: 8,
  md: 16,
} as const;