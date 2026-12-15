import type { Metadata } from "next";

import { AuthPage } from "@/views/auth-page";

export const metadata: Metadata = { title: "Вход", };
export default function LoginRoute() { return <AuthPage mode="login" />; }