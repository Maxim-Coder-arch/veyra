"""Playwright checks against Next with deterministic HTTP responses."""
import os
from urllib.parse import parse_qs, urlparse
from playwright.sync_api import sync_playwright, expect

base = os.environ.get("SEARCH_TEST_URL", "http://127.0.0.1:3621")
calls, catalogs, waiting = [], [], []
channels = [dict(id=f"00000000-0000-4000-8000-00000000000{i}", name=f"Channel {i}",
                 slug=f"studio{i}", subscribersCount=100, description="Description", avatarUrl=None)
            for i in (1, 2)]


def video(i, kind="Video"):
    return dict(videoId=f"{kind}-{i}", title=f"{kind} {i}", channelName="Public studio",
                authorName="Private owner", channelId=channels[0]["id"], contentType=kind,
                publishedAt="2026-01-01T00:00:00Z", durationSeconds=15, viewsCount=12)


def section(items):
    return dict(total=len(items), items=items)


def respond(route):
    url = urlparse(route.request.url)
    params = parse_qs(url.query)
    if url.path == "/api/search":
        if params["q"] == ["retry"]:
            assert params.get("types") == ["Short"], params
        q = params["q"][0]
        calls.append(q)
        if q == "retry" and calls.count(q) == 1:
            return route.fulfill(status=503, json={})
        if q == "slow":
            waiting.append(route)
            return
        return route.fulfill(json=dict(
            total=16, videos=section([video(i) for i in range(4)]),
            shorts=section([video(i, "Short") for i in range(8)]), channels=section(channels),
            categories=section([dict(id=i, name=i) for i in ("Music", "Games")])))
    if url.path == "/api/channel/catalog":
        catalogs.append(params["search"][0])
        return route.fulfill(json=dict(page=1, totalPages=1, items=[
            dict(channel, bannerUrl=None, publications=[video(11), video(12, "Short")])
            for channel in reversed(channels)]))
    if url.path == "/api/videos":
        if params["categoryId"] == ["Games"]:
            return route.fulfill(status=503, json={})
        return route.fulfill(json=dict(items=[dict(video=video(10))]))
    if url.path == "/api/search/suggestions":
        return route.fulfill(json=[])
    route.fulfill(status=401 if url.path.startswith("/api/auth") else 404, json={})


with sync_playwright() as pw:
    browser = pw.chromium.launch(executable_path=os.environ.get("CHROMIUM"))
    page = browser.new_page(viewport=dict(width=1600, height=920))
    page.route("**/api/**", respond)
    page.add_init_script("localStorage.setItem('veyra-welcome-seen','true')")
    errors = []
    page.on("pageerror", lambda e: errors.append(e))
    page.goto(base + "/search")
    expect(page.get_by_text("Введите запрос", exact=False)).to_be_visible()
    assert not calls
    field = page.get_by_role("combobox", name="Поиск видео")
    field.fill("  studio  ")
    field.press("Enter")
    expect(page.get_by_text("Найдено: 16")).to_be_visible()
    expect(page.get_by_text("Private owner")).to_have_count(0)
    videos = page.locator('ul[aria-label="Видео"]')
    shorts = page.locator('ul[aria-label="Shorts"]')
    expect(videos).to_have_count(2)
    expect(shorts.first.locator("li")).to_have_count(7)
    page.locator('[aria-label="Категории"][role="group"]').scroll_into_view_if_needed()
    expect(page.get_by_text("Не удалось загрузить превью.")).to_be_visible()
    expect(page.get_by_text("Video 10", exact=True)).to_be_visible()
    page.evaluate("window.scrollTo(0,document.body.scrollHeight)")
    expect(page.get_by_text("Channel 2", exact=True)).to_be_visible()
    assert catalogs == ["studio"], catalogs
    assert calls == ["  studio  "], calls
    for width in [1600, 1000, 768, 390]:
        page.set_viewport_size(dict(width=width, height=800))
        page.wait_for_timeout(350)
        assert page.evaluate("document.documentElement.scrollWidth <= innerWidth"), width
        if width in (1600, 390):
            for lane, size in [(videos, 3), (shorts, 7 if width == 1600 else 2)]:
                columns = lane.first.evaluate("el => getComputedStyle(el).gridTemplateColumns.split(' ').length")
                assert columns == (1 if width == 390 and lane is videos else size), (width, columns)
    field.fill("different")
    field.press("Enter")
    expect(page.get_by_role("heading", name="Поиск: different")).to_be_visible()
    page.go_back()
    expect(page.get_by_role("heading", name="Поиск: studio")).to_be_visible()
    page.go_forward()
    expect(page.get_by_role("heading", name="Поиск: different")).to_be_visible()
    assert calls == ["  studio  ", "different"], calls
    page.get_by_role("button", name="Параметры поиска").click()
    page.get_by_text("Пользовательские настройки").click()
    for label in ["Видео", "Каналы", "Категории"]:
        page.get_by_role("dialog").get_by_label(label, exact=True).uncheck()
    page.get_by_text("Готово", exact=True).click()
    field.fill("different")
    field.press("Enter")
    expect(videos).to_have_count(0)
    expect(shorts).to_have_count(2)
    page.go_back()
    expect(videos).to_have_count(2)
    page.go_forward()
    expect(videos).to_have_count(0)
    expect(shorts).to_have_count(2)
    assert calls.count("different") == 2, calls
    page.evaluate("localStorage.setItem('veyra-theme','light')")
    page.goto(base + "/search?q=retry&types=Short")
    expect(page.locator("html")).to_have_attribute("data-theme", "light")
    page.get_by_role("button", name="Повторить").click()
    expect(page.get_by_text("Найдено: 16")).to_be_visible()
    page.goto(base + "/search?q=slow&types=Short")
    expect(page.get_by_label("Загрузка результатов поиска")).to_be_visible()
    page.wait_for_timeout(300)
    assert waiting
    page.goto(base + "/search?q=direct&types=Video")
    waiting.pop().abort()
    expect(videos).to_have_count(2)
    expect(shorts).to_have_count(0)
    page.reload()
    expect(videos).to_have_count(2)
    assert calls.count("direct") == 2, calls
    assert not errors, errors
    page.unroute_all(behavior="wait")
    browser.close()
    print("Search results browser checks passed")
