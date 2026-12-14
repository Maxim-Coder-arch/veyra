"use client";

import type { ComponentProps } from "react";

type VideoLinkProps = Omit<ComponentProps<"a">, "onClick" | "href"> & { href?: string };

export function VideoLink({ href, ...props }: VideoLinkProps) {
  return (
    <a
      {...props}
      aria-disabled={href ? undefined : true}
      href={href ?? "#"}
      onClick={href ? undefined : (event) => event.preventDefault()}
    />
  );
}
