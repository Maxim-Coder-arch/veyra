import type { ReactNode } from "react";

import { LayoutTemplate } from "@/app/layout-template";

export default function MainLayout({ children, }: Readonly<{ children: ReactNode }>) { return <LayoutTemplate>{children}</LayoutTemplate>; }