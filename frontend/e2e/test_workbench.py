import os

import pytest
from playwright.sync_api import Error as PlaywrightError
from playwright.sync_api import Page, expect, sync_playwright

BASE_URL = os.getenv("WORKBENCH_BASE_URL", "http://127.0.0.1:4200").rstrip("/")


@pytest.fixture(scope="session")
def browser():
    with sync_playwright() as playwright:
        try:
            browser = playwright.chromium.launch(headless=True)
        except PlaywrightError as error:
            pytest.skip(f"Chromium is not installed for Playwright: {error}")
        yield browser
        browser.close()


@pytest.fixture
def page(browser):
    context = browser.new_context(viewport={"width": 1440, "height": 960})
    page = context.new_page()
    yield page
    context.close()


def open_dashboard(page: Page) -> None:
    try:
        page.goto(BASE_URL, wait_until="domcontentloaded", timeout=15_000)
    except PlaywrightError as error:
        pytest.fail(
            f"Angular application is not reachable at {BASE_URL}. "
            f"Start the frontend and Development backend before running E2E tests: {error}"
        )


def test_dashboard_and_claims_queue_navigation(page: Page) -> None:
    open_dashboard(page)
    expect(page.get_by_role("heading", name="Claims Dashboard")).to_be_visible()

    page.get_by_role("link", name="View work queue").click()
    expect(page.get_by_role("heading", name="Claims Work Queue")).to_be_visible()
    expect(page.locator(".filter-form")).to_be_visible()
    expect(page.locator(".table-frame")).to_be_visible()


def test_claim_detail_and_claim_sections_are_reachable(page: Page) -> None:
    open_dashboard(page)
    page.get_by_role("link", name="Work Queue").click()
    expect(page.get_by_role("heading", name="Claims Work Queue")).to_be_visible()

    first_claim = page.locator("a.claim-link").first
    if first_claim.count() == 0:
        pytest.skip("The Development adjuster has no claims; claim detail journey is unavailable.")

    first_claim.click()
    expect(page.locator("nav[aria-label='Claim sections']")).to_be_visible()
    expect(page.locator(".claim-header h1")).to_be_visible()

    sections = [
        ("Activity", "Activity Timeline"),
        ("Documents", "Documents"),
        ("Communications", "Repairer Communications"),
    ]
    for navigation_label, page_heading in sections:
        page.locator(".primary-nav").get_by_role("link", name=navigation_label, exact=True).click()
        expect(page.get_by_role("heading", name=page_heading)).to_be_visible()


def test_responsive_navigation_is_keyboard_dismissible(page: Page) -> None:
    open_dashboard(page)
    page.set_viewport_size({"width": 390, "height": 844})

    toggle = page.get_by_role("button", name="Open navigation")
    expect(toggle).to_be_visible()
    toggle.click()
    expect(page.get_by_role("button", name="Close navigation")).to_have_attribute(
        "aria-expanded", "true"
    )

    page.keyboard.press("Escape")
    expect(page.get_by_role("button", name="Open navigation")).to_have_attribute(
        "aria-expanded", "false"
    )
    expect(page.evaluate("document.activeElement === document.querySelector('.navigation-toggle')")).to_be(
        True
    )
    expect(
        page.evaluate("document.documentElement.scrollWidth <= document.documentElement.clientWidth")
    ).to_be(True)


def test_problem_details_error_state_is_actionable(page: Page) -> None:
    page.route(
        "**/api/v1/workbench/summary",
        lambda route: route.fulfill(
            status=503,
            content_type="application/problem+json",
            body='{"title":"Claims service unavailable","detail":"Try again later."}',
        ),
    )
    open_dashboard(page)

    expect(page.get_by_text("Claims service unavailable")).to_be_visible()
    expect(page.get_by_role("button", name="Try again")).to_be_visible()
