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

Flavors that write front matter (Pandoc and MultiMarkdown) include the title, author, date and
description in it:

snippet: sample_readability_frontmatter
