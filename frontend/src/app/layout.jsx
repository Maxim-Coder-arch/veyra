import "./globals.css";

export const metadata = {
  title: {
    default: "veyra — видеоплатформа",
    template: "%s — veyra",
  },
  description:
    "Видеоплатформа veyra: лента, карточки видео, поиск и просмотр.",
};

export default function RootLayout({ children }) {
  return (
    <html lang="ru">
      <body>{children}</body>
    </html>
  );
}
