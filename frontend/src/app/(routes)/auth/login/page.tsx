import type { Metadata } from "next";

import { AuthPage } from "@/views/auth-page";

export const metadata: Metadata = { 
    title: "Вход",
}

const LoginRoute = () => { 
    return (
        <AuthPage mode="login" />
    )
}

export default LoginRoute;