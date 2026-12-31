"""Run against Next with Playwright for Python and Chromium. All API traffic is isolated."""
import os
from urllib.parse import parse_qs, urlparse
from playwright.sync_api import sync_playwright, expect

base = os.environ.get("SEARCH_TEST_URL", "http://127.0.0.1:3621")
user = dict(id="viewer", username="tester", displayName="Tester")
history = [dict(id="entry", query="Personal", lastUsedAt="2026-01-01T00:00:00Z")]
empty_results = {name: dict(total=0, items=[]) for name in ("videos", "shorts", "categories", "channels")}
empty_results["total"] = 0
signed_in = False
calls = []
waiting = []


def respond(route):
    request = route.request
    url = urlparse(request.url)
    params = parse_qs(url.query)
    path = url.path
    if path == "/api/auth/refresh" and signed_in:
        return route.fulfill(json=dict(user=user, accessToken="test"))
    if path == "/api/auth/me" and signed_in:
        return route.fulfill(json=user)
    if path == "/api/users/me/preferences":
        return route.fulfill(json=dict(theme="dark", language="ru"))
    if path.startswith("/api/search"):
        calls.append((path, params))
        if path == "/api/search/suggestions":
            q = params["q"][0]
            if q == "slow":
                waiting.append(route)
                return
            return route.fulfill(json=[dict(query=q + suffix, source="popular") for suffix in [" one", " two"]])
        if path.startswith("/api/search/history"):
            assert signed_in and request.headers.get("authorization") == "Bearer test"
            if request.method == "DELETE":
                history.clear()
            return route.fulfill(json=history)
        if params["q"] == ["next one"]:
            assert ("authorization" in request.headers) == signed_in
        if params["q"] == ["touch one"]:
            waiting.append(route)
            return
        if params["q"] == ["fail"]:
            return route.fulfill(status=400, json=dict(message="Ошибка запроса"))
        return route.fulfill(json=empty_results)
    route.fulfill(status=401 if path.startswith("/api/auth") else 404, json={})


with sync_playwright() as pw:
    browser = pw.chromium.launch(executable_path=os.environ.get("CHROMIUM"), args=["--disable-dev-shm-usage", "--disk-cache-size=1"])
    page = browser.new_page()
    errors = []
    page.on("pageerror", lambda error: errors.append(error))
    page.route("**/api/**", respond)
    page.add_init_script("localStorage.setItem('veyra-welcome-seen','true')")
    page.goto(base + "/feed", timeout=120000)
    settings = page.get_by_role("button", name="Параметры поиска")
    field = page.get_by_role("combobox", name="Поиск видео")
    options = page.get_by_role("listbox").get_by_role("option")
    expect(settings).to_be_enabled(timeout=30000)
    field.fill("s")
    page.wait_for_timeout(350)
    assert not calls
    field.fill("sl")
    field.fill("slo")
    field.fill("slow")
    page.wait_for_timeout(450)
    assert len(calls) == 1 and waiting
    field.fill("next")
    expect(options).to_have_count(2)
    waiting.pop().fulfill(json=[dict(query="obsolete", source="popular")])
    expect(options.first).to_have_text("next one")
    field.press("ArrowUp")
    expect(options.last).to_have_attribute("aria-selected", "true")
    field.press("ArrowDown")
    expect(options.first).to_have_attribute("aria-selected", "true")
    field.press("Escape")
    expect(field).to_have_attribute("aria-expanded", "false")
    settings.click()
    page.get_by_text("Пользовательские настройки").click()
    dialog = page.get_by_role("dialog")
    for label in ["Shorts", "Каналы", "Категории"]:
        dialog.get_by_label(label, exact=True).uncheck()
    expect(dialog.get_by_label("Видео", exact=True)).to_be_disabled()
    dialog.get_by_label("Дата публикации").select_option("week")
    page.get_by_text("Автоматический подбор").click()
    page.keyboard.press("Escape")
    page.reload()
    settings.click()
    page.get_by_text("Пользовательские настройки").click()
    expect(dialog.get_by_label("Дата публикации")).to_have_value("week")
    dialog.get_by_text("Готово").click()
    field.fill("next")
    expect(options).to_have_count(2)
    field.press("ArrowDown")
    field.press("Enter")
    page.wait_for_url("**/search?q=next+one&types=Video&period=week", timeout=15000)
    expect(page.get_by_role("heading", name="Ничего не найдено")).to_be_visible()
    assert [params for path, params in calls if path == "/api/search"] == [
        dict(q=["next one"], types=["Video"], period=["week"], cycles=["2"])]
    field.fill("")
    field.click()
    expect(options.first).to_have_text("next one")
    signed_in = True
    page.reload()
    expect(settings).to_be_enabled()
    field.click()
    expect(options.first).to_have_text("Personal")
    form_box = page.get_by_role("search").bounding_box()
    panel_box = page.get_by_role("listbox").locator("..").bounding_box()
    assert abs(form_box["y"] + form_box["height"] - panel_box["y"]) < 1
    assert panel_box["x"] < form_box["x"]
    expect(page.get_by_role("heading", name="Ничего не найдено")).to_be_visible()
    assert len([path for path, _ in calls if path == "/api/search"]) == 2
    page.get_by_label("Удалить из истории: Personal").click()
    expect(options).to_have_count(0)
    assert not history
    signed_in = False
    page.reload()
    expect(settings).to_be_enabled()
    field.click()
    expect(options.first).to_have_text("next one")
    page.get_by_text("Очистить всю историю поиска").click()
    expect(options).to_have_count(0)
    field.fill("fail")
    field.press("Enter")
    expect(page.get_by_text("Ошибка запроса")).to_be_visible()
    page.evaluate("localStorage.setItem('veyra-theme','light')")
    page.goto(base + "/feed")
    expect(settings).to_be_enabled()
    expect(page.locator("html")).to_have_attribute("data-theme", "light")
    page.emulate_media(reduced_motion="reduce")
    for width in [320, 390, 768, 1024, 1440]:
        page.set_viewport_size(dict(width=width, height=700))
        field.fill("test" + str(width))
        expect(options).to_have_count(2)
        for element in [field, options.first, settings]:
            box = element.bounding_box()
            assert box and 0 <= box["x"] <= width - box["width"] + 1, (width, box)
        settings.click()
        expect(dialog).to_be_visible()
        assert dialog.evaluate("d => d.scrollWidth <= d.clientWidth")
        page.keyboard.press("Escape")
    mobile = browser.new_page(viewport=dict(width=390, height=760), is_mobile=True, has_touch=True)
    mobile.route("**/api/**", respond)
    mobile.add_init_script("localStorage.setItem('veyra-welcome-seen','true')")
    mobile.goto(base + "/feed")
    mobile_field = mobile.get_by_role("combobox", name="Поиск видео")
    mobile_field.fill("touch")
    mobile.get_by_role("option").first.tap()
    expect(mobile.get_by_label("Найти", exact=True)).to_be_disabled()
    mobile_field.press("Enter")
    mobile_field.press("Enter")
    mobile.wait_for_timeout(300)
    assert len(waiting) == 1
    assert calls[-1] == ("/api/search", dict(q=["touch one"], cycles=["2"]))
    waiting.pop().fulfill(json=empty_results)
    mobile.wait_for_url("**/search?q=touch+one")
    assert not errors, errors
    browser.close()
    print("Search browser checks passed")
