# Contributing to StaticWGen

Thank you for your interest in contributing to StaticWGen! This guide will help you get started.

## Getting Started

1. Fork the repository
2. Clone your fork: `git clone https://github.com/your-username/StaticWGen.git`
3. Create a feature branch from `dev`: `git checkout -b feature/my-feature dev`
4. Install prerequisites: [.NET 11 SDK](https://dotnet.microsoft.com/download)

## Development Workflow

### Building

```bash
dotnet run build.cs -- build-website --site-base-url "http://localhost:3000" --site-title "Test"
```

### Development Server

```bash
dotnet run build.cs -- watch --site-base-url "http://localhost:3000" --site-title "Test"
```

This starts a live-reload server on http://localhost:3000.

### Running the tests

```bash
dotnet run build.cs -- test
```

`build-website` also validates the generated site (links, accessibility, SEO) and fails on any error.

## Submitting Changes

1. Ensure the build passes locally
2. Title your PR as a [Conventional Commit](https://www.conventionalcommits.org) (`feat:`, `fix:`, `docs:`, …) — it becomes the squash commit that release-please reads to version and write CHANGELOG.md
3. Push your branch and open a pull request against `dev`
4. Fill out the PR template

## Branch Strategy

- `dev` — active development and releases: target your PRs here; release-please keeps a release PR open and merging it tags `vX.Y.Z`

## Code Style

- Follow existing C# conventions in the codebase
- Keep each pipeline step in its own `src/StaticWGen.Core/Site/Site.<Step>.cs` partial file; `build/Build.cs` only maps parameters and calls `Site`
- Use Serilog structured logging (`Information`, `Warning`, `Error`)

## Reporting Issues

Use the [issue templates](https://github.com/Atypical-Consulting/StaticWGen/issues/new/choose) for bug reports and feature requests.

## License

By contributing, you agree that your contributions will be licensed under the MIT License.
