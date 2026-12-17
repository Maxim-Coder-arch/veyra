import { Providers } from "@/app/providers";
import { AppRouter } from "@/app/router";
import { WindowTitleBar } from "@/widgets/window-titlebar";

function App(): React.JSX.Element {
  return (
    <Providers>
      <WindowTitleBar />
      <AppRouter />
    </Providers>
  );
}

export default App;
