"""Category relevance check: a candidate must really match the Veyra category."""

from __future__ import annotations

import re

from media_seeder.config import CategoryRule


def matches_category(text: str, rule: CategoryRule) -> bool:
    """Returns True when text contains at least one keyword of the category rule."""

    lowered = text.lower()
    for keyword in rule.keywords:
        if " " in keyword:
            if keyword in lowered:
                return True
        elif re.search(rf"(?<!\w){re.escape(keyword)}(?!\w)", lowered):
            return True
    return False


def category_rule(settings, category: str) -> CategoryRule | None:
    return next((rule for rule in settings.categories if rule.category == category), None)
