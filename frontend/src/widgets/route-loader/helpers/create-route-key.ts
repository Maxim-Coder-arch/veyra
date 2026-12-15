type SearchParamsLike = { toString: () => string };

export function createRouteKey(pathname: string, searchParams: SearchParamsLike) {
  const query = searchParams.toString();

  return query ? `${pathname}?${query}` : pathname;
}

export function createLocationRouteKey(location: Location | URL = window.location) {
  return createRouteKey(location.pathname, new URLSearchParams(location.search));
}