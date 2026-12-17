import { Link } from "@/shared/ui/link";
import type { VideoLinkProps } from "../../model/types";

export const VideoLink = ({ href, ...props }: VideoLinkProps) => {
  return (
      <Link {...props} href={href} />
  );
}
