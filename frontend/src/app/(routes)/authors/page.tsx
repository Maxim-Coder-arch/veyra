import type { Metadata } from "next";

import { AuthorsPage } from "@/views/authors-page";

export const metadata: Metadata = { 
  title: "Авторы" 
}

const AuthorsRoute = () => {
  return <AuthorsPage />;
}

export default AuthorsRoute;