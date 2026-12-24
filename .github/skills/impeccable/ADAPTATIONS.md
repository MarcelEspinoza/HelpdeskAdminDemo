<!-- Modified distribution notice for Impeccable 4.13.20. -->

# Docs-only adaptations

Impeccable is derived from version 4.13.20, upstream commit `58fa66eaad7bd67fb51aa1dc0ad2161d1e4d1f4c`, under Apache-2.0. The upstream LICENSE and NOTICE are retained.

The executable launcher, browser scripts, support data, and `.gitattributes` have been removed. Engine-dependent live, live-setup, generate, hooks, and doctor references have been removed. Initialization and routing are manual; retained upstream references carry an overriding docs-only safety notice and may still describe engine-dependent steps that must be skipped.

Whitespace was normalized in `reference/extract.md`, `reference/harden.md`, and `reference/optimize.md`.

Emil Kowalski's 21 MIT-licensed skills are derived from commit `82d613b20ae1ef6e8c1951232d8f8edabf784f95`; `write-swift` and `animate-expo` are not included. Routing, layout-shift verification, and data-sharing boundaries have been adapted. Their individual MIT licenses remain alongside the skills.
