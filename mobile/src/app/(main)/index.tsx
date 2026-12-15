import { mockFeed } from "@/mocks/feed";
import { MainPage } from "@/views/main-page";

export default function HomeRoute() {
  return <MainPage {...mockFeed} />;
}
