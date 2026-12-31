"""Production Next build with controlled browser speech events, no microphone access."""
import os
from urllib.parse import parse_qs, urlparse
from playwright.sync_api import sync_playwright, expect

base = os.environ.get("SEARCH_TEST_URL", "http://127.0.0.1:3621")
searches = []


def respond(route):
    url = urlparse(route.request.url)
    if url.path == "/api/search":
        searches.append(parse_qs(url.query))
        empty = dict(total=0, items=[])
        return route.fulfill(json=dict(total=0, videos=empty, shorts=empty, channels=empty, categories=empty))
    if url.path == "/api/search/suggestions":
        return route.fulfill(json=[])
    route.fulfill(status=401, json={})


with sync_playwright() as pw:
    browser = pw.chromium.launch(executable_path=os.environ.get("CHROMIUM"))
    page = browser.new_page(viewport=dict(width=390, height=800))
    page.route("**/api/**", respond)
    page.add_init_script("""
      localStorage.setItem('veyra-welcome-seen','true');
      window.SpeechRecognition = undefined;
      window.webkitSpeechRecognition = class {
        start() { window.mic = this; this.onstart(); }
        abort() { this.cancelled = true; this.onerror({error:'aborted'}); }
        stop() { this.onend(); }
        say(text, isFinal) {
          this.onresult({results:[Object.assign([{transcript:text}], {isFinal})]});
        }
      };
    """)
    page.goto(base + "/search")
    field = page.get_by_role("combobox", name="Поиск видео")
    button = page.get_by_role("button", name="Голосовой ввод")
    dialog = page.get_by_role("dialog")
    expect(button).to_be_enabled(timeout=20000)
    assert page.evaluate("!window.mic")
    field.fill("Старт")
    button.click()
    expect(dialog).to_be_visible()
    assert page.evaluate("mic.lang === 'ru-RU' && mic.interimResults && !mic.continuous")
    page.evaluate("mic.say('Стражи',false)")
    expect(dialog).to_contain_text("Стражи")
    page.keyboard.press("Escape")
    expect(dialog).not_to_be_visible()
    assert page.evaluate("mic.cancelled")
    page.evaluate("mic.say('Поздний ответ',true); mic.onend()")
    expect(field).to_have_value("Старт")
    button.click()
    page.evaluate("mic.onerror({error:'not-allowed'})")
    expect(dialog).to_contain_text("Нет доступа")
    dialog.get_by_text("Повторить").click()
    page.evaluate("mic.say('Стражи галактики',true)")
    dialog.get_by_text("Завершить ввод").click()
    expect(field).to_have_value("Стражи галактики")
    expect(field).to_be_focused()
    assert not searches
    field.fill("Стражи галактики 2022")
    field.press("Enter")
    expect(page.get_by_text("Ничего не найдено")).to_be_visible()
    assert len(searches) == 1 and searches[0]["q"] == ["Стражи галактики 2022"]
    page.evaluate("window.SpeechRecognition = window.webkitSpeechRecognition; window.webkitSpeechRecognition = undefined")
    button.click()
    page.evaluate("mic.say('Привет',true); mic.onend()")
    expect(field).to_have_value("Привет")
    page.evaluate("window.SpeechRecognition = undefined")
    button.click()
    expect(dialog).to_contain_text("не поддерживает")
    browser.close()
    print("Voice search browser checks passed")
