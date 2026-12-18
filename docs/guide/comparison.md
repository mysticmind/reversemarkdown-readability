# Coming from Readability or Defuddle

The result's fields line up with both:

| ReverseMarkdown.Readability | [Readability](https://github.com/mozilla/readability) (Firefox Reader View) | [Defuddle](https://github.com/kepano/defuddle) |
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
| `WordCount` | `length` (characters) | `wordCount` |
| `SchemaOrg`, `MetaTags` | | `schemaOrgData`, `metaTags` |
| `Diagnostics` | | `debug` |
| `Document` (Markdown DOM) | | |

It runs in .NET with no JavaScript runtime or browser, works on HTML you already have, and is
trimming and Native AOT ready.
