import type { Metadata } from "next";

import { AuthPage } from "@/views/auth-page";

export const metadata: Metadata = { 
    title: "Регистрация", 
}

const RegisterRoute = () => { 
    return (
        <AuthPage mode="register" />
    )
}

export default RegisterRoute;