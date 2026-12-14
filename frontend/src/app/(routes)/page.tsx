import { mockFeed } from "@/app/mocks/feed";
import { MainPage } from "@/views/main-page";

export default function Home() {
  return <MainPage {...mockFeed} />;
}
