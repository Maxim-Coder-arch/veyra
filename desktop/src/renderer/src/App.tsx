import { Providers } from "@/app/providers";
import { AppRouter } from "@/app/router";
import { WindowTitleBar } from "@/widgets/window-titlebar";

const App = (): React.JSX.Element => (
  <Providers>
    <WindowTitleBar />
    <AppRouter />
  </Providers>
);

export default App;
