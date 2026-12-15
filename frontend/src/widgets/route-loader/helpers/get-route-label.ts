import {
  fallbackRouteLabel,
  homeRouteLabel,
  routeLabels,
} from "../models/route-labels.data";

export function getRouteLabel(pathname: string) {
  if (pathname === "/") {
    
    return homeRouteLabel;
  }

  const route = routeLabels.find(
    ({ prefix }) => pathname === prefix || pathname.startsWith(`${prefix}/`),
  );

  return route?.label ?? fallbackRouteLabel;
}