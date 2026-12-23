# Changelog

## [0.3.0](https://github.com/Atypical-Consulting/StaticWGen/compare/v0.2.0...v0.3.0) (2026-12-23)


### ⚠ BREAKING CHANGES

* './build.sh BuildWebsite' is now 'dotnet run build.cs -- build-website'; NUKE_* environment variables are now ISOTOPE_*, and .nuke/parameters.json is gone (its defaults live in build.cs; use .env or ISOTOPE_* to override them).
* pages in sub-folders of input/ keep their folder in the URL (input/posts/x.md is now /posts/x.html instead of /x.html).

### Added

* **cli:** ship the generator as the staticwgen dotnet tool ([#152](https://github.com/Atypical-Consulting/StaticWGen/issues/152)) ([50a0a78](https://github.com/Atypical-Consulting/StaticWGen/commit/50a0a784b31a0e9e6a164554952a93ec82860c85))
* **cli:** staticwgen mcp, the site as MCP tools for AI agents ([#153](https://github.com/Atypical-Consulting/StaticWGen/issues/153)) ([7624fde](https://github.com/Atypical-Consulting/StaticWGen/commit/7624fdea3c6942482b5f3aa7ed198188e629b224))
* sections, section index pages and configurable taxonomies ([#156](https://github.com/Atypical-Consulting/StaticWGen/issues/156)) ([c913ef0](https://github.com/Atypical-Consulting/StaticWGen/commit/c913ef048e96fc362c6e6bdbca230b6d7e1ad0a2))
* staticwgen serve --admin, a no-code editor with Decap CMS ([#154](https://github.com/Atypical-Consulting/StaticWGen/issues/154)) ([0eb82cd](https://github.com/Atypical-Consulting/StaticWGen/commit/0eb82cdaa2edfd07014b935737c549602c1fad97))
* **themes:** layouts, partials, data files, data menus and WebP pictures ([#155](https://github.com/Atypical-Consulting/StaticWGen/issues/155)) ([e381227](https://github.com/Atypical-Consulting/StaticWGen/commit/e381227eae6c850082f0a915083084153846cb1b))


### Changed

* align with portfolio ADRs (Isotope build, CPM, net10+net11 library, local CI) ([#159](https://github.com/Atypical-Consulting/StaticWGen/issues/159)) ([d06e23d](https://github.com/Atypical-Consulting/StaticWGen/commit/d06e23d7d316f07c7d79daaae1678b160dd9dfb4))
* move the generator engine from the NUKE build into StaticWGen.Core ([#150](https://github.com/Atypical-Consulting/StaticWGen/issues/150)) ([cd765ab](https://github.com/Atypical-Consulting/StaticWGen/commit/cd765abc9389c73cf988808e3ae75d031d726823))


### Documentation

* describe the Isotope build in the sample content and copy the accepted ADRs ([#160](https://github.com/Atypical-Consulting/StaticWGen/issues/160)) ([f82904c](https://github.com/Atypical-Consulting/StaticWGen/commit/f82904c86bacaf6ee49bb3e2205b0893b810c25d))

## [0.2.0](https://github.com/Atypical-Consulting/StaticWGen/compare/v0.1.1...v0.2.0) (2026-11-24)


### Added

* start a new site from the repository as a GitHub template ([#149](https://github.com/Atypical-Consulting/StaticWGen/issues/149)) ([2dea26d](https://github.com/Atypical-Consulting/StaticWGen/commit/2dea26d64e3a8eaf52895a9642bc455ddc9ad1be))
* **themes:** make the docs and minimal themes production-ready ([#146](https://github.com/Atypical-Consulting/StaticWGen/issues/146)) ([7207418](https://github.com/Atypical-Consulting/StaticWGen/commit/720741809e80cc38a5183812e93fc5233b13c1f1))


### Documentation

* document content transformers and how to write one ([#148](https://github.com/Atypical-Consulting/StaticWGen/issues/148)) ([c88b686](https://github.com/Atypical-Consulting/StaticWGen/commit/c88b686f90ac7fbec5177bcb3bfa950738630428))

## [0.1.1](https://github.com/Atypical-Consulting/StaticWGen/compare/v0.1.0...v0.1.1) (2026-11-24)


### Fixed

* **docker:** send security headers on every response and allow the hosts the site loads ([#142](https://github.com/Atypical-Consulting/StaticWGen/issues/142)) ([5c7632f](https://github.com/Atypical-Consulting/StaticWGen/commit/5c7632f0e3e32d080f4e1b22661e3daa719a7d93))


### Changed

* deploy GitHub Pages from dev ([#145](https://github.com/Atypical-Consulting/StaticWGen/issues/145)) ([128b631](https://github.com/Atypical-Consulting/StaticWGen/commit/128b631632b19a7515a31c946736d5e47e7fcb81))
* make themes/default the default theme and drop template/ ([#144](https://github.com/Atypical-Consulting/StaticWGen/issues/144)) ([a3e8272](https://github.com/Atypical-Consulting/StaticWGen/commit/a3e827285e1d29300fbe7acd317bff03a9b382ef))

## 0.1.0 (2026-11-24)


### Changed

* make StaticWGen.Core the single Markdown pipeline ([#138](https://github.com/Atypical-Consulting/StaticWGen/issues/138)) ([#139](https://github.com/Atypical-Consulting/StaticWGen/issues/139)) ([c25b970](https://github.com/Atypical-Consulting/StaticWGen/commit/c25b970d1a331b49f503f09133f3124bc03507c7))
* release with release-please ([#135](https://github.com/Atypical-Consulting/StaticWGen/issues/135)) ([1086bb4](https://github.com/Atypical-Consulting/StaticWGen/commit/1086bb48beb1838939dbc81f4256363df3b11ba5))
* start release-please at 0.1.0 ([#137](https://github.com/Atypical-Consulting/StaticWGen/issues/137)) ([13c95f9](https://github.com/Atypical-Consulting/StaticWGen/commit/13c95f9e8885402a4ea9274cde3ff4045b988392))
