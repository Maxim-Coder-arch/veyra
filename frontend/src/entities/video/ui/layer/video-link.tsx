import Link from "next/link";
import type { VideoLinkProps } from "../../model/types";

export const VideoLink = ({ href, ...props }: VideoLinkProps) => {
  return (
      <Link {...props} href={href} />
  );
}
