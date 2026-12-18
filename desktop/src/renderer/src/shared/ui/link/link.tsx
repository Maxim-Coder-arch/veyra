import { Link as RouterLink, type LinkProps } from "react-router-dom";

export interface AppLinkProps extends Omit<LinkProps, "to"> {
  href: string;
}

export const Link = ({ href, ...props }: AppLinkProps) => (
  <RouterLink to={href} {...props} />
);
