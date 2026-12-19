from __future__ import annotations

import json

import jsonschema

from media_seeder.config import GIB
from conftest import REPO_ROOT


def test_library_limits_and_targets(real_settings):
    assert real_settings.max_library_bytes == 8 * GIB
    assert real_settings.targets.regular == 35
    assert real_settings.targets.short == 15
    assert real_settings.authors.count == 22
    assert len(real_settings.categories) == 15
    assert len(real_settings.creators_pool) >= real_settings.authors.count


def test_search_queries_reference_real_categories(real_settings):
    names = real_settings.category_names()
    for query in (*real_settings.search.regular, *real_settings.search.short):
        assert query.category in names


def test_examples_match_schemas():
    examples = REPO_ROOT / "examples"
    schemas = REPO_ROOT / "schemas"
    for example_name, schema_name in (
        ("creators.example.json", "creators.schema.json"),
        ("videos.example.json", "videos.schema.json"),
        ("seed-batch.example.json", "seed-batch.schema.json"),
    ):
        payload = json.loads((examples / example_name).read_text(encoding="utf-8"))
        schema = json.loads((schemas / schema_name).read_text(encoding="utf-8"))
        jsonschema.Draft202012Validator(schema).validate(payload)
