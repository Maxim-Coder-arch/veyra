from __future__ import annotations

from media_seeder.matching import category_rule, matches_category


def test_keyword_requires_word_boundary(real_settings):
    science = category_rule(real_settings, "Наука")
    assert science is not None
    assert matches_category("ESO News 2024", science)
    assert not matches_category("Holiday resort tour", science)


def test_phrase_keyword_matches_substring(real_settings):
    films = category_rule(real_settings, "Фильмы и анимация")
    assert films is not None
    assert matches_category("Award Winning Animated Short Film - Koji", films)
    assert not matches_category("Who Owns The Content", films)


def test_unknown_category_returns_none(real_settings):
    assert category_rule(real_settings, "Нет такой категории") is None
