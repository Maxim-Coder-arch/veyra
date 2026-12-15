import type { VideoLinkProps } from "../../model/types";

export const VideoLink = ({ href, ...props }: VideoLinkProps) => {
  return (
    //<a
    //  {...props}
    //  aria-disabled={href ? undefined : true}
    //  href={href ?? "#"}
    //  onClick={href ? undefined : (event) => event.preventDefault()}
    ///>
      <a {...props} href={href} />
  );
}
