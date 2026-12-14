
import { mockFeed } from "@/app/mocks/feed";
import { MainPage } from "@/views/main-page";

const Home = () => {
  return <MainPage {...mockFeed} />;
}

export default Home;