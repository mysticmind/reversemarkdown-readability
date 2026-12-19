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
| `Title`, `Author`, `Published`, `Description` | `title`, `author`, `published`, `description` |
| `Url` | `url`: the canonical URL, or `BaseUrl` when the page names none |
| `SiteName`, `Domain`, `Image`, `Favicon`, `Language` | `site`, `domain`, `image`, `favicon`, `language` |
| `WordCount` | `word_count` |

The default fields are title, author, published, description and url. A field the page has no value
for is left out. Strings are always double-quoted, so a title with a colon or quotes stays valid
YAML. With `FrontMatter` on, Pandoc and MultiMarkdown write this block instead of their own. It is
added to `Markdown` only; rendering `Document` again does not include it.
