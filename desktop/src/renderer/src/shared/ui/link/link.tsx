import { Link as RouterLink, type LinkProps } from "react-router-dom";

export interface AppLinkProps extends Omit<LinkProps, "to"> {
  href: string;
}

export function Link({ href, ...props }: AppLinkProps) {
  return <RouterLink to={href} {...props} />;
}
