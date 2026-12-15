"use client";

import { Suspense } from "react";

import { RouteLoaderOverlay } from "./components/route-loader-overlay";

export function RouteLoader() {
  return (
    <Suspense fallback={null}>
      <RouteLoaderOverlay />
    </Suspense>
  );
}