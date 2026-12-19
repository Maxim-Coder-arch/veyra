"""Veyra development media seeder.

Prepares a local library of legally usable videos and JSON manifests consumed by
the .NET BackendSeeder. This package never talks to PostgreSQL, S3 or FFmpeg
transcoding pipelines; it only searches, downloads, probes and describes media.
"""

__version__ = "0.1.0"
MANIFEST_VERSION = 1
