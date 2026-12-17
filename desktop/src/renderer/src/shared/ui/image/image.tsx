import type { CSSProperties, ImgHTMLAttributes } from "react";

export interface AppImageProps
  extends Omit<
    ImgHTMLAttributes<HTMLImageElement>,
    "src" | "width" | "height" | "loading"
  > {
  src: string;
  alt: string;
  fill?: boolean;
  width?: number;
  height?: number;
  sizes?: string;
  quality?: number;
  priority?: boolean;
  preload?: boolean;
}

function normalizeSrc(src: string) {
  // В собранном Electron приложение открывается с file://, поэтому
  // абсолютные пути к public-ассетам нужно делать относительными.
  return src.startsWith("/media/") ? src.slice(1) : src;
}

export function Image({
  src,
  alt,
  fill,
  width,
  height,
  sizes,
  quality: _quality,
  priority,
  preload,
  style,
  ...rest
}: AppImageProps) {
  const isEager = Boolean(priority || preload);

  const imageStyle: CSSProperties | undefined = fill
    ? { position: "absolute", inset: 0, width: "100%", height: "100%", ...style }
    : style;

  return (
    <img
      alt={alt}
      decoding="async"
      fetchPriority={isEager ? "high" : undefined}
      loading={isEager ? "eager" : "lazy"}
      sizes={sizes}
      src={normalizeSrc(src)}
      style={imageStyle}
      {...rest}
      height={fill ? undefined : height}
      width={fill ? undefined : width}
    />
  );
}
