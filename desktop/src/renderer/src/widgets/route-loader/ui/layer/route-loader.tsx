import { Suspense } from "react";

import { RouteProgress } from "./components/route-progress";

export const RouteLoader = () => (
  <Suspense fallback={null}>
    <RouteProgress />
  </Suspense>
);