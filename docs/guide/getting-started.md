# Getting started

**ReverseMarkdown.Readability** gets the main content of a web page: the article, without
navigation, ads, sidebars, cookie banners and other page furniture, as clean Markdown, together with
the page's title, author, publication date and other metadata. It works like Firefox Reader View
([Readability](https://github.com/mozilla/readability)) and [Defuddle](https://github.com/kepano/defuddle), written from scratch on AngleSharp and ReverseMarkdown.

::: warning Early version
ReverseMarkdown.Readability is an early version (0.x). The API may change before 1.0, and extraction
results improve between versions.
:::

## Install

It is a separate package that builds on ReverseMarkdown:

```bash
dotnet add package ReverseMarkdown.Readability
```

## Quick start

`ExtractMainContent` is an extension method on `Converter`, so the converter's flavor and options
decide how the Markdown is written. Given the HTML of a blog post with a navigation bar, a share bar,
a sidebar and a footer:

snippet: sample_readability_extract

Only the article remains. The page title is returned separately (see below), so the heading that
repeats it is dropped from the content.

Links and emphasis always come out as Markdown, even in the GitHub and CommonMark flavors, whose
default for ordinary conversion is to keep inline tags as HTML.

## Fetching a page

`ExtractMainContent` takes the page's HTML rather than a URL. Getting the HTML is a separate job
with many valid answers (a plain HTTP request, a headless browser for pages that render with
JavaScript, a crawler, a proxy service, a cache or an archive), so it stays yours to choose. It also
keeps extraction free of network calls: synchronous, deterministic and safe to run on untrusted
input.

With `HttpClient`, pass the page's URL as `BaseUrl` so its relative links and images resolve:

snippet: sample_readability_fetch

To skip reading the page into a string first, pass the response stream instead. The encoding comes
from a byte order mark or the page's `<meta charset>`, otherwise UTF-8; when a server names the
encoding only in its `Content-Type` header, use the string overload above.

snippet: sample_readability_fetch_stream

For going through a proxy, identifying your client, and pages that render with JavaScript, see
[Converting a web page](https://mysticmind.github.io/reversemarkdown-net/guide/getting-started#converting-a-web-page), which applies here too.

## Built on ReverseMarkdown

The Markdown is written by [ReverseMarkdown](https://mysticmind.github.io/reversemarkdown-net/),
the HTML to Markdown converter for .NET. Everything in its documentation applies to the extracted
content: [flavors](https://mysticmind.github.io/reversemarkdown-net/flavors/),
[configuration](https://mysticmind.github.io/reversemarkdown-net/configuration) and
[HTML preprocessing](https://mysticmind.github.io/reversemarkdown-net/preprocessing).
