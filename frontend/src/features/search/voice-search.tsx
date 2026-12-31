import { Mic } from "lucide-react";
import { useEffect, useRef, useState } from "react";
import { Modal } from "@/shared/ui/modal";
import { recognizer, voiceError } from "./voice-input";
import styles from "./settings.module.scss";

interface Props {
  className: string;
  disabled: boolean;
  onText: (text: string) => void;
}

export function VoiceSearch({ className, disabled, onText }: Props) {
  const session = useRef<ReturnType<typeof recognizer> | null>(null);
  const timer = useRef<number | undefined>(undefined);
  const [phase, setPhase] = useState<"idle" | "starting" | "listening" | "stopping" | "error">("idle");
  const [message, setMessage] = useState("");

  function release() {
    window.clearTimeout(timer.current);
    const previous = session.current;
    session.current = null;
    previous?.abort();
  }

  function close() {
    release();
    setPhase("idle");
  }

  useEffect(() => {
    function hide() {
      if (document.hidden) close();
    }
    document.addEventListener("visibilitychange", hide);
    window.addEventListener("pagehide", close);
    return () => {
      document.removeEventListener("visibilitychange", hide);
      window.removeEventListener("pagehide", close);
      release();
    };
  }, []);

  function fail(message: string) {
    release();
    setMessage(message);
    setPhase("error");
  }

  function start() {
    if (session.current) return;
    let engine: ReturnType<typeof recognizer>;
    try {
      engine = recognizer();
    } catch (error) {
      fail(error instanceof Error ? error.message : voiceError("unavailable"));
      return;
    }

    session.current = engine;
    setPhase("starting");
    setMessage("");
    let transcript = "";
    engine.onstart = () => {
      if (session.current === engine) setPhase("listening");
    };
    engine.onresult = ({ results }) => {
      if (session.current !== engine) return;
      const parts = Array.from(results);
      const text = parts.map(part => part[0].transcript.trim()).join(" ").trim();
      setMessage(text);
      if (parts.every(part => part.isFinal)) transcript = text;
    };
    engine.onerror = event => {
      if (session.current === engine) fail(voiceError(event.error));
    };
    engine.onend = () => {
      if (session.current !== engine) return;
      session.current = null;
      window.clearTimeout(timer.current);
      if (!transcript) return fail(voiceError("no-speech"));
      if (transcript.length > 160) return fail("Запрос длиннее 160 символов. Скажите короче.");
      setPhase("idle");
      onText(transcript);
    };
    timer.current = window.setTimeout(() => fail(voiceError("no-speech")), 30000);
    try {
      engine.start();
    } catch (error) {
      fail(voiceError(error instanceof Error ? error.name : "aborted"));
    }
  }

  function stop() {
    if (!session.current) return;
    setPhase("stopping");
    window.clearTimeout(timer.current);
    timer.current = window.setTimeout(() => fail(voiceError("network")), 5000);
    session.current.stop();
  }

  return (
    <>
      <button type="button" className={className} disabled={disabled}
        aria-label="Голосовой ввод" aria-haspopup="dialog" title="Голосовой ввод" onClick={start}>
        <Mic aria-hidden="true" />
      </button>
      {phase !== "idle" && (
        <Modal open onClose={close} title="Голосовой ввод">
          <div className={styles.settings}>
            <strong role="status">
              {phase === "starting" ? "Подключаем микрофон…" : phase === "stopping" ? "Распознаём речь…"
                : phase === "error" ? "Не удалось ввести запрос" : "Слушаю…"}
            </strong>
            {message && <p role={phase === "error" ? "alert" : undefined}>{message}</p>}
            {phase === "error"
              ? <button type="button" onClick={start}>Повторить</button>
              : phase === "starting"
                ? <button type="button" onClick={close}>Отмена</button>
                : <button type="button" disabled={phase === "stopping"} onClick={stop}>Завершить ввод</button>}
          </div>
        </Modal>
      )}
    </>
  );
}
