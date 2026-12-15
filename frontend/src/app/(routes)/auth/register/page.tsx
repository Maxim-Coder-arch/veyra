import type { Metadata } from "next";

import { AuthPage } from "@/views/auth-page/ui/layer/auth-page";

export const metadata: Metadata = { title: "Регистрация", };

export default function RegisterRoute() { return <AuthPage mode="register" />; }