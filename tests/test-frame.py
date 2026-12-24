"""Offline test for FrameTest.html. Requires Playwright and Chromium."""
import os
from pathlib import Path
import shutil

from playwright.sync_api import sync_playwright

with sync_playwright() as playwright:
    browser = playwright.chromium.launch(executable_path=os.getenv("CHROMIUM") or shutil.which("chromium"))
    page = browser.new_page(viewport={"width": 1280, "height": 800}, color_scheme="dark")
    errors = []
    page.on("pageerror", lambda err: errors.append(str(err)))
    page.set_content((Path(__file__).resolve().parents[1] / "FrameTest.html").read_text(encoding="utf-8"))
    assert page.evaluate("stats([10,10,10,10,60])") == ["50.0", "60.0", 1]
    assert page.evaluate("p95(Array(19).fill(16).concat([72]))") == "16.0"
    page.click("#start")
    page.click("#start")
    history = page.locator("#history li")
    assert not history.count()
    page.click("#start")
    page.set_viewport_size({"width": 1200, "height": 800})
    page.wait_for_function("el('status').textContent.includes('视口改变')", timeout=3000)
    page.click("#start")
    page.wait_for_function("!active", timeout=20000)
    assert history.count() == 1 and float(page.locator("#p95").inner_text()) > 0
    page.select_option("#mode", "wheel")
    page.click("#start")
    page.wait_for_function("!active", timeout=20000)
    assert history.count() == 1 and "不足" in page.locator("#status").inner_text()
    page.click("#start")
    page.wait_for_function("previous !== undefined", timeout=5000)
    assert page.locator("#mode").is_disabled()
    page.hover(".panel")
    for i in range(60):
        page.mouse.wheel(0, 80 if i % 20 < 10 else -80)
        page.wait_for_timeout(65)
    page.wait_for_function("!active", timeout=20000)
    assert history.count() == 2 and "滚动等待" in history.first.inner_text()
    assert 0 <= float(page.locator("#rate").inner_text()) < 10000
    assert not page.locator("#mode").is_disabled()
    page.select_option("#mode", "auto")
    assert page.evaluate("panel.scrollTop === 0")
    page.set_viewport_size({"width": 390, "height": 800})
    assert page.evaluate("document.body.scrollWidth===innerWidth")
    assert not errors, errors
    print("PASS  FrameTest statistics, cancellation, resize, automatic, insufficient and real wheel samples")
    browser.close()
