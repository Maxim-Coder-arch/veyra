import type { Metadata } from "next";

import { PageStub } from "@/shared/ui/page-stab";

export const metadata: Metadata = { title: "Для вас", };

export default function ForYouRoute() { return <PageStub title="Для вас" />; }