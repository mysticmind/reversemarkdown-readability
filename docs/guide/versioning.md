# Versioning

ReverseMarkdown.Readability follows [Semantic Versioning](https://semver.org/) from 1.0 on: a
minor or patch release never removes or changes public API, and anything that does waits for the
next major version. The public API is tracked in the repository, and a build that changes it
without saying so fails.

## What counts as a breaking change

Removing or changing a public type, member or parameter, or changing what the library does in a
way that code depends on, such as a front matter key name.

These are not breaking changes, and can come in any minor release:

- **Better extraction.** Different content or metadata for a page, when the result is closer to
  the article: a new site adapter, a better scoring rule, a metadata field found where it was
  missed before. Pin the version if your output must not change.
- **New API.** New options, new members on results, new `ExtractionSource` or `AssetKind` values,
  new optional members on `SiteAdapter`. Code that switches over an enum should have a default case.

## AngleSharp and ReverseMarkdown in the API

Some of the public API uses types from the two libraries this package is built on:

| Type | Library | Where you meet it |
|---|---|---|
| `Converter` | ReverseMarkdown | `ExtractMainContent` and `ExtractMainContentAsync` are extension methods on it |
| `MarkdownDocument` | ReverseMarkdown | `MainContent.Document` |
| `IDocument`, `IElement` | AngleSharp | `OnDocumentParsed`, `OnBeforeConvert`, `SiteAdapterContext.Document`, `SiteContent` |

These are part of this package's contract. A new major version of either library that changes
those types means a new major version of this package. Minor and patch releases of both are
picked up freely; the package asks for the lowest version it needs (ReverseMarkdown 6.5.0, which
brings AngleSharp 1.11.2 or later), so your application can use any newer 1.x release of
AngleSharp.

## Previews

Versions such as `1.0.0-preview.1` come before a release. Their API can still change from one
preview to the next; each change is listed in the release notes.
