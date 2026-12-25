import type { Metadata } from "next";

import { AuthorsPage } from "@/views/authors-page";

export const metadata: Metadata = { title: "Авторы" };

export default function AuthorsRoute() {
  return <AuthorsPage />;
}
