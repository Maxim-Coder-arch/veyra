import { SearchPage } from "@/views/search";

export const metadata = {
  title: "Поиск",
};

export default async function SearchRoute({ searchParams }) {
  const params = await searchParams;
  const query = Array.isArray(params.q) ? params.q[0] : params.q;

  return <SearchPage query={query ?? ""} />;
}
