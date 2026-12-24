# ReverseMarkdown.Readability

[![NuGet](https://img.shields.io/nuget/v/ReverseMarkdown.Readability.svg)](https://www.nuget.org/packages/ReverseMarkdown.Readability/)
[![Build](https://github.com/mysticmind/reversemarkdown-readability/actions/workflows/ci.yaml/badge.svg)](https://github.com/mysticmind/reversemarkdown-readability/actions/workflows/ci.yaml)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)

Reader-mode main-content extraction for .NET. Give it the HTML of a web page and get back the
article as clean Markdown, without navigation, ads, sidebars, cookie banners and other page
furniture, along with the page's title, author, publication date and other metadata.

It works like Firefox Reader View ([Readability](https://github.com/mozilla/readability)) and [Defuddle](https://github.com/kepano/defuddle)
(the engine behind the Obsidian Web Clipper), written from scratch on
[AngleSharp](https://anglesharp.github.io/) and [ReverseMarkdown](https://github.com/mysticmind/reversemarkdown-net).
Useful wherever web pages feed into something else: RAG pipelines, AI agents, article clipping
and archiving.

- **Measured:** tested against all 250 pages of Defuddle's test corpus, 96.4% mean content F1. A
  page whose score drops fails the build.
- **No network calls:** it takes HTML, not a URL, so fetching (HttpClient, a headless browser, a
  proxy) stays your choice.
- **Explainable:** a diagnostics log shows the element it chose and every element it removed, and why.
- **Trim and Native AOT compatible:** targets netstandard2.0, net8.0, net9.0 and net10.0.

Full documentation: [mysticmind.github.io/reversemarkdown-readability](https://mysticmind.github.io/reversemarkdown-readability/).

## Install

```bash
dotnet add package ReverseMarkdown.Readability
```

## Usage

```cs
using ReverseMarkdown;
using ReverseMarkdown.Readability;

var converter = new Converter(new Config { Flavor = Config.MarkdownFlavor.GitHub });

MainContent article = converter.ExtractMainContent(html, new ExtractOptions
{
    BaseUrl = new Uri("https://example.com/blog/my-post"), // resolves relative links and images
});

Console.WriteLine(article.Title);
Console.WriteLine(article.Author);
Console.WriteLine(article.Published);
Console.WriteLine(article.Markdown);
```

## Sponsors

Built and maintained in my spare time. [Sponsoring](https://github.com/sponsors/mysticmind) keeps it fast
and up to date; Silver sponsors and above get their logo here.

### Featured sponsor

ReverseMarkdown.Readability is sponsored by [Byteful](https://byteful.com/?utm_source=github&utm_medium=github-sponsor&utm_campaign=reversemarkdown_net_github_sponsorship).

[![Sponsor advertisement: Byteful, ethically sourced proxies, built in the UK. Use code REVERSEMD10 for 10% off.](https://raw.githubusercontent.com/mysticmind/reversemarkdown-net/master/assets/sponsors/slot-1.png)](https://byteful.com/?utm_source=github&utm_medium=github-sponsor&utm_campaign=reversemarkdown_net_github_sponsorship)

*Sponsored. Claims in the banner are Byteful's own.*

**Your logo here?** [Become a sponsor](https://github.com/sponsors/mysticmind).

## What you get

| Property | [Readability](https://github.com/mozilla/readability) (Firefox) | [Defuddle](https://github.com/kepano/defuddle) |
|---|---|---|
| `Markdown` | | `contentMarkdown` |
| `Html` | `content` | `content` |
| `Text` | `textContent` | |
| `Title` | `title` | `title` |
| `Author` | `byline` | `author` |
| `Description` | `excerpt` | `description` |
| `SiteName` | `siteName` | `site` |
| `Published` | `publishedTime` | `published` |
| `Language` | `lang` | `language` |
| `Image`, `Favicon`, `Domain` | | `image`, `favicon`, `domain` |
| `WordCount` | | `wordCount` |
| `SchemaOrg`, `MetaTags` | | `schemaOrgData`, `metaTags` |
| `Diagnostics` | | `debug` |
| `Document` (Markdown DOM) | | |

## When a page comes out wrong

Turn on diagnostics to see which element was chosen and everything that was removed:

```cs
var article = converter.ExtractMainContent(html, new ExtractOptions { Diagnostics = true });
Console.WriteLine(article.Diagnostics!.ContentElement);
foreach (var removal in article.Diagnostics.Removals)
    Console.WriteLine(removal);
```

Then steer it with `ContentSelector` (use this element), `RemoveSelectors` (also remove these)
or `KeepSelectors` (never remove these).

## Documentation

- [Getting started](https://mysticmind.github.io/reversemarkdown-readability/guide/getting-started)
- [Metadata](https://mysticmind.github.io/reversemarkdown-readability/guide/metadata)
- [Steering and diagnostics](https://mysticmind.github.io/reversemarkdown-readability/guide/steering)
- [Coming from Readability or Defuddle](https://mysticmind.github.io/reversemarkdown-readability/guide/comparison)
- [ReverseMarkdown documentation](https://mysticmind.github.io/reversemarkdown-net/): flavors, configuration and preprocessing, which all apply to the extracted content.

## Building

```bash
dotnet build src/ReverseMarkdown.Readability.sln -c Release
dotnet test src/ReverseMarkdown.Readability.Test/ReverseMarkdown.Readability.Test.csproj -c Release
```

The tests include the [Defuddle corpus](src/ReverseMarkdown.Readability.Test/DefuddleCorpus/README.md)
ratchet. Pages that come out wrong make good issues: attach the HTML or the URL.

## Related

- [ReverseMarkdown](https://github.com/mysticmind/reversemarkdown-net): the HTML to Markdown converter this package builds on.
- [Mozilla Readability](https://github.com/mozilla/readability) and [Defuddle](https://github.com/kepano/defuddle): the extractors whose approach this follows.

## License

[MIT](LICENSE)
