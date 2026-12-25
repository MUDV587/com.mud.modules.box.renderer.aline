# Changelog

All notable changes to this package will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [0.1.1] - 2026-12-25

### Fixed

- Falls back to `Camera.main` when `targetCamera` is not assigned.
- Zero or negative stroke widths no longer draw a 0.5 px hairline.
- Rounded and square strokes are drawn as a single closed polyline so corners join cleanly.
- Demo scripts track and display `Last: none / confirmed / cleared` in the stats bar; refreshed README and preview screenshot.

## [0.1.0] - 2026-12-23

### Added

- Initial package: `AlineSelectionBoxRenderer` with Screen/WorldXZ, fill, inside stroke, dashes/dots, animated dashes, corner radius, dash shape, stroke offset and layering (partial).
