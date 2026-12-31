"""Run against Next with Playwright and isolated, overlapping HTTP pages."""
import os
from urllib.parse import parse_qs, urlparse
from playwright.sync_api import sync_playwright, expect

base = os.environ.get("SEARCH_TEST_URL", "http://127.0.0.1:3621")
date = "2026-01-01T00:00:00Z"
user = dict(id="viewer", username="tester", displayName="Tester")
widths = (320, 390, 767, 768, 1023, 1024, 1440)
calls = []


def uid(i):
    return f"00000000-0000-4000-8000-{i:012}"


def video(i, kind="Video"):
    return dict(videoId=uid(i), contentType=kind, channelId=uid(90),
                channelName="Кино и путешествия", publishedAt=date, description="Кино",
                title=f"{i} Стражи Галактики: Праздничный спецвыпуск (2022) | Дубляж Red Head Sound",
                durationSeconds=119, viewsCount=1234567890)


def channel(i):
    return dict(id=uid(i), name=f"Канал {i}", slug=f"studio{i}", subscribersCount=100,
                videosCount=12, description="Описание", latestVideo=video(i, "Short" if i % 2 else "Video"),
                publications=[video(j, "Short" if j % 2 else "Video") for j in range(4)])


def category(i):
    return dict(id=uid(i), name=f"Категория {i}", videos=[video(i)])


def rank(kind, ids):
    return dict(status="ready", items=[
        dict(entityId=uid(i), currentViews=i, previousViews=0, netSubscribers=i,
             video=video(i, "Short" if kind == "shorts" else "Video"),
             channel=channel(i), category=category(i)) for i in ids])


def respond(route):
    url = urlparse(route.request.url)
    path, params = url.path, parse_qs(url.query)
    later = "cursor" in params or params.get("page") == ["2"]
    ids = range(12, 14) if later else range(1, 13)
    # The second response deliberately repeats its cursor and its first item.
    more = dict(hasMore=True, nextCursor="next", feedSessionId=uid(98))
    if later:
        calls.append(path)
    if path == "/api/auth/refresh":
        return route.fulfill(json=dict(user=user, accessToken="test"))
    if path == "/api/auth/me":
        return route.fulfill(json=user)
    if path == "/api/users/me/preferences":
        return route.fulfill(json=dict(theme="dark", language="ru"))
    if path == "/api/category":
        return route.fulfill(json=[category(1)])
    if path == "/api/channel/catalog":
        return route.fulfill(json=dict(items=[channel(i) for i in ids], page=2 if later else 1, totalPages=2))
    if path.startswith("/api/channel/"):
        return route.fulfill(json=channel(90))
    if path == "/api/trending":
        return route.fulfill(json={k: rank(k, [1, 2]) for k in ("videos", "shorts", "authors", "categories")})
    if path.startswith("/api/trending/"):
        return route.fulfill(json=dict(**rank(path.split("/")[-1], ids), **more))
    if path in ("/api/videos", "/api/feed/home"):
        kind = params.get("contentType", ["Video"])[0]
        if later:
            assert params["feedSessionId"] == [uid(98)]
        return route.fulfill(json=dict(**more, mode="Popular",
            items=[dict(video=video(i, kind), position=i) for i in ids],
            shorts=[dict(video=video(i, "Short"), position=i) for i in range(20, 27)]))
    if path.endswith("/watch"):
        return route.fulfill(json=dict(video=video(95), likesCount=2, dislikesCount=0, commentsCount=0,
            channel=dict(channelId=uid(90), channelName="Кино", subscribersCount=10)))
    if path.endswith("/related"):
        return route.fulfill(json=dict(**more, items=[video(i) for i in ids]))
    if path.endswith("/comments"):
        return route.fulfill(json=dict(items=[], hasMore=False))
    if path == "/api/videos/my":
        return route.fulfill(json=dict(items=[dict(**video(i), id=uid(i), isReadyForPlayback=True)
                                               for i in ids], page=2 if later else 1, totalPages=2))
    if "/library/" in path:
        return route.fulfill(json=dict(**more, items=[
            dict(video=video(i, "Short" if i == 13 else "Video"), lastViewedAt=date, likedAt=date,
                 lastCommentedAt=date, userCommentsCount=1, progressPercent=12, channelId=uid(i),
                 channelSlug=f"studio{i}", channelName=f"Канал {i}", subscribersCount=i) for i in ids]))
    if path == "/api/search":
        return route.fulfill(json=dict(total=13, videos=dict(total=13, items=[video(i) for i in ids]),
            shorts=dict(items=[]), categories=dict(items=[]), channels=dict(items=[]), nextCursor="next"))
    route.fulfill(status=404, json={})


def check(page, path):
    calls.clear()
    page.goto(base + path)
    main = page.locator("main")
    print("checking", path, flush=True)
    more = main.get_by_role("button", name="Показать ещё")
    overview = path in ("/trending", "/for-you", "/channels/" + uid(90))
    # Short lists may already have loaded their last page before the first assertion.
    expect(main.locator("li a[href]").first).to_be_visible(timeout=20000)
    for width in widths:
        page.set_viewport_size(dict(width=width, height=800))
        page.wait_for_timeout(320 if width == 1024 else 80)
        assert page.evaluate("document.documentElement.scrollWidth <= innerWidth"), (path, width)
        if path == "/trending/authors":
            expect(main.locator('a[aria-label^="Shorts: "][href^="/shorts/"]').first).to_be_visible()
            expect(main.locator('a[aria-label^="Видео: "][href^="/video/"]').first).to_be_visible()
        if path == "/":
            cards = main.locator('section[aria-labelledby="home-shorts"] li:visible')
            expect(cards).to_have_count(6 if width < 768 else 7)
            assert cards.evaluate_all("els => els.every(el => el.offsetWidth >= 136)"), width
            assert main.locator("time").first.evaluate("el=>el.parentElement.scrollWidth<=el.parentElement.clientWidth")
        if path == "/authors":
            assert main.locator("article a h3").first.evaluate("""el => {
                const a = el.closest('a').getBoundingClientRect()
                return el.getBoundingClientRect().top >= a.top && el.parentElement.scrollWidth <= el.closest('a').clientWidth
            }"""), width
    if not overview:
        page.evaluate("window.scrollTo(0,document.body.scrollHeight)")
        expect(more).to_have_count(0, timeout=15000)
        expect(main.get_by_role("button", name="Загрузка…")).to_have_count(0)
        expect(main.get_by_role("button", name="Повторить")).to_have_count(0)
        page.wait_for_timeout(250)
        selector = "article" if path == "/authors" else "ul > li"
        if path == "/":
            selector = "#home-videos + ul > li"
        elif path == "/trending/categories":
            selector = "article"
        expect(main.locator(selector)).to_have_count(13, timeout=15000)
        assert len(calls) == 1, (path, calls)
    else:
        assert not calls, (path, calls)
    print("ok", path, flush=True)


def center_x(locator):
    box = locator.bounding_box()
    return box["x"] + box["width"] / 2


def related_videos(page):
    calls.clear()
    page.goto(base + "/video/" + uid(95))
    cards = page.locator('section[aria-labelledby="watch-related"] article')
    expect(cards.first).to_be_visible(timeout=20000)
    logo = page.locator('a[aria-label="Veyra — главная"] svg')
    home = page.locator('nav a[href="/"] svg')
    for width in (320, 768, 1440):
        page.set_viewport_size(dict(width=width, height=800))
        page.evaluate("window.scrollTo(0, 0)")
        page.wait_for_timeout(400)
        assert abs(center_x(logo) - center_x(home)) < 1
        before = [icon.bounding_box()["y"] for icon in (logo, home)]
        page.evaluate("window.scrollTo(0, 155)")
        page.wait_for_function("scrollY >= 155")
        assert before == [icon.bounding_box()["y"] for icon in (logo, home)]
        # A sticky header can still be covered by the separate video surface.
        assert page.evaluate("!!document.elementFromPoint(innerWidth / 2, 25)?.closest('header')")
    page.evaluate("window.scrollTo(0,document.body.scrollHeight)")
    expect(cards).to_have_count(13, timeout=15000)
    assert calls == ["/api/videos/" + uid(95) + "/related"]


def change_while_loading(page):
    waiting = []

    def hold_next(route):
        if "cursor=" in route.request.url:
            waiting.append(route)
        elif "categoryId=" in route.request.url:
            route.fulfill(json=dict(items=[dict(video=video(70), position=1)], shorts=[],
                                    hasMore=False, feedSessionId=uid(97)))
        else:
            respond(route)

    page.route("**/api/feed/home*", hold_next)
    page.set_viewport_size(dict(width=390, height=800))
    page.goto(base + "/")
    page.get_by_role("button", name="Показать ещё").scroll_into_view_if_needed()
    expect(page.get_by_role("button", name="Загрузка…")).to_be_disabled()
    for _ in range(3):
        page.evaluate("window.scrollTo(0,document.body.scrollHeight)")
    page.get_by_role("button", name="Категория 1").click()
    expect(page.locator("main h3").first).to_contain_text("70 Стражи")
    assert len(waiting) == 1
    waiting.pop().fulfill(json=dict(items=[dict(video=video(99), position=13)], shorts=[], hasMore=False))
    page.wait_for_timeout(200)
    expect(page.locator("main h3")).to_have_count(1)
    expect(page.locator("main h3")).to_contain_text("70 Стражи")
    page.unroute("**/api/feed/home*", hold_next)


def navigation(page):
    page.goto(base + "/trending/videos")
    expect(page.locator("main li a").first).to_be_visible(timeout=20000)
    toggle = page.locator('button[aria-controls="feed-navigation-links"]')
    for width in widths:
        page.set_viewport_size(dict(width=width, height=800))
        page.wait_for_timeout(300)
        if width < 1024:
            toggle.click()
            expect(page.locator("dialog[open]")).to_be_visible()
        branch = page.locator('button[aria-controls="feed-navigation-trending"]')
        if branch.get_attribute("aria-expanded") == "true":
            branch.click()
        expect(page.locator('nav a[href="/trending"]')).to_have_attribute("aria-current", "location")
        branch.click()
        expect(page.locator('nav a[href="/trending/videos"]')).to_have_attribute("aria-current", "location")
        if width < 1024:
            page.keyboard.press("Escape")
            expect(toggle).to_be_focused()
            expect(page.locator("dialog[open]")).to_have_count(0)
        else:
            home = page.locator('nav a[href="/"] svg')
            assert abs(center_x(toggle) - center_x(home)) < 1
            toggle.click()
            expect(toggle).to_have_attribute("aria-expanded", "false")
            assert abs(center_x(toggle) - center_x(home)) < 1
            toggle.click()
    for path in ["/settings", "/profile"]:
        page.set_viewport_size(dict(width=320, height=800))
        page.goto(base + path)
        expect(page.get_by_role("combobox", name="Поиск видео")).to_be_visible()


if __name__ == "__main__":
    with sync_playwright() as pw:
        browser = pw.chromium.launch(executable_path=os.environ.get("CHROMIUM"))
        page = browser.new_page(viewport=dict(width=390, height=800))
        page.add_init_script("localStorage.setItem('veyra-welcome-seen','true')")
        page.route("**/api/**", respond)
        errors = []
        page.on("pageerror", lambda e: errors.append(e))
        paths = ["/", "/feed", "/authors", "/trending", "/search?q=test", "/search?categoryId=" + uid(1),
                 "/channels/" + uid(90), "/channels/" + uid(90) + "/videos", "/channels/" + uid(90) + "/shorts",
                 "/for-you"]
        paths.extend("/trending/" + kind for kind in ["videos", "shorts", "authors", "categories"])
        paths.extend("/for-you/" + kind for kind in ["history", "liked", "commented", "subscriptions", "uploads"])
        for path in paths:
            check(page, path)
        navigation(page)
        change_while_loading(page)
        assert not errors, errors
        related_videos(page)
        browser.close()
        print("Feed checks passed")
