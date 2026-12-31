// Web Speech recognition is still prefixed in some browsers.
interface Recognition {
  lang: string;
  continuous: boolean;
  interimResults: boolean;
  onstart: () => void;
  onresult: (event: { results: SpeechRecognitionResultList }) => void;
  onerror: (event: { error: string }) => void;
  onend: () => void;
  start(): void;
  stop(): void;
  abort(): void;
}

type Browser = Window & {
  SpeechRecognition?: new () => Recognition;
  webkitSpeechRecognition?: new () => Recognition;
};

export function recognizer() {
  const browser = window as Browser;
  if (!browser.isSecureContext) throw new Error("Для голосового ввода откройте сайт по HTTPS.");
  const Engine = browser.SpeechRecognition ?? browser.webkitSpeechRecognition;
  if (!Engine) throw new Error("Этот браузер не поддерживает голосовой ввод. Введите запрос с клавиатуры.");
  const instance = new Engine();
  instance.lang = "ru-RU";
  instance.continuous = false;
  instance.interimResults = true;
  return instance;
}

export function voiceError(code: string) {
  switch (code) {
    case "not-allowed":
    case "NotAllowedError":
      return "Нет доступа к микрофону. Разрешите его в настройках браузера и устройства.";
    case "audio-capture":
      return "Микрофон недоступен. Проверьте подключение и настройки устройства.";
    case "no-speech":
      return "Не удалось расслышать запрос. Попробуйте ещё раз.";
    case "network":
      return "Сервис распознавания недоступен. Проверьте подключение к интернету.";
    case "language-not-supported":
    case "service-not-allowed":
      return "Распознавание речи недоступно в этом браузере. Введите запрос с клавиатуры.";
    default:
      return "Голосовой ввод прервался. Попробуйте ещё раз.";
  }
}
