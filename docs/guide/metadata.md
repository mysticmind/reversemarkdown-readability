# Metadata

The page's metadata comes back alongside the content. Each field is read from the most specific
source available: OpenGraph and article tags, JSON-LD (schema.org), standard meta tags, and finally
the page itself (a byline or date written next to the headline, the nearest `<time>`).

snippet: sample_readability_metadata

| Property | What it holds |
|---|---|
| `Markdown`, `Html`, `Text` | The main content as Markdown, as cleaned HTML, and as plain text |
| `Document` | The parsed Markdown DOM, to reshape or chunk before rendering |
| `Title` | The headline, without a trailing site name ("- Wikipedia", "\| Site") |
| `Author`, `Description`, `SiteName` | Byline, summary and publisher |
| `Published`, `PublishedDate` | The date as written, and parsed |
| `Language`, `Image`, `Favicon`, `Url`, `Domain` | Page language, lead image, icon, canonical URL and host |
| `WordCount` | Words in the main content |
| `Assets` | The images, videos and audio files in the main content (see [Media](#media)) |
| `SchemaOrg`, `MetaTags` | The raw JSON-LD blocks and meta tags, for anything else you need |
| `Source`, `Diagnostics` | How the content was chosen, and why (see [Diagnostics](/guide/steering#diagnostics)) |

## Front matter

Flavors that write front matter (Pandoc and MultiMarkdown) include the title, author, date and
description in it:

snippet: sample_readability_frontmatter

To get YAML front matter in any flavor, set `FrontMatter`. `FrontMatterFields` picks the page
properties to write and their order, and `FrontMatterExtra` adds your own keys after them. A
sequence of strings, such as tags, is written as a YAML list.

snippet: sample_readability_yaml_frontmatter

| Field | YAML key |
|---|---|
| `Title`, `Author`, `Description` | `title`, `author`, `description` |
| `Published` | `published`: ISO 8601, a timestamp such as `2026-03-27T18:09:00-04:00` when the page gives a time and a date such as `2026-03-27` when it does not; the page's text when it is not a recognizable date |
| `Url` | `url`: the canonical URL, or `BaseUrl` when the page names none |
| `SiteName`, `Domain`, `Image`, `Favicon`, `Language` | `site`, `domain`, `image`, `favicon`, `language` |
| `WordCount` | `word_count` |

The default fields are title, author, published, description and url. A field the page has no value
for is left out, and when none has a value no block is written. Strings are always double-quoted,
so a title with a colon or quotes stays valid YAML. With `FrontMatter` on, Pandoc and MultiMarkdown
write this block instead of their own. The entries are in `Document.Meta.FrontMatter`, so rendering
`Document` again includes the block; change or remove entries there before you render it.

## Media

`Assets` lists the images, videos and audio files the main content refers to, in document order
and without duplicates, with absolute URLs when the page's URL is known. To save a page for offline
reading, download them and set `RewriteAssetUrl` to point the output at your copies:

snippet: sample_readability_assets

`RewriteAssetUrl` is called for each place a URL appears. Return `null` to keep a URL. `Assets`
always lists the original URLs, and inline `data:` images are not listed.
