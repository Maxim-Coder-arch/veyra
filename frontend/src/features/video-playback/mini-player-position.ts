export type PlayerCorner = "top-left" | "top-right" | "bottom-left" | "bottom-right";

export interface PlayerPoint { x: number; y: number }

export interface PlayerLimits {
  left: number;
  top: number;
  right: number;
  bottom: number;
}

export function miniPlayerPoint(point: PlayerPoint, limits: PlayerLimits): PlayerPoint {
  return {
    x: Math.max(limits.left, Math.min(point.x, limits.right)),
    y: Math.max(limits.top, Math.min(point.y, limits.bottom)),
  };
}

export function nearestCorner(point: PlayerPoint, limits: PlayerLimits): PlayerCorner {
  const horizontal = point.x < (limits.left + limits.right) / 2 ? "left" : "right";
  const vertical = point.y < (limits.top + limits.bottom) / 2 ? "top" : "bottom";
  return `${vertical}-${horizontal}`;
}

export function cornerPoint(corner: PlayerCorner, limits: PlayerLimits): PlayerPoint {
  return {
    x: corner.endsWith("left") ? limits.left : limits.right,
    y: corner.startsWith("top") ? limits.top : limits.bottom,
  };
}
