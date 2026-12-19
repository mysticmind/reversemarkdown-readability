# Steering and diagnostics

The heuristics fit most article pages. When a page comes out wrong, these options take over.

`ContentSelector` names the content element outright, skipping scoring:

snippet: sample_readability_contentselector

`RemoveSelectors` removes more, and `KeepSelectors` protects elements from every removal pass:

snippet: sample_readability_removekeep

Each removal pass can also be switched off on its own: `RemoveHiddenElements`,
`RemoveExactSelectors`, `RemovePartialSelectors` and `RemoveLowScoring`, as well as
`RemoveTitleHeading` and `RemoveImages`.

`HeadingOffset` moves every heading down (positive) or up (negative) by that many levels, within
H1 to H6. With 1, the content's H1 becomes H2, which leaves H1 free for a note's own title.

## Hooks

For changes no selector can express, two callbacks hand you the AngleSharp DOM.
`OnDocumentParsed` gets the whole page before any cleanup, and what it changes is seen by both
the metadata and content selection. `OnBeforeConvert` gets the chosen, cleaned content element
just before it becomes Markdown, and its changes show up in `Markdown`, `Html`, `Text` and
`WordCount`.

snippet: sample_readability_hooks

The page is parsed more than once (for the metadata, and for each extraction pass), and
`OnDocumentParsed` runs on every parse, so keep it free of side effects outside the document.
`OnBeforeConvert` runs once.

## Site adapters

Some pages are not articles: issue threads, Q&A pages, forums, documentation platforms. Generic
scoring can treat their short posts as clutter. A site adapter knows one site's markup and hands
back the content directly.

Two are built in:

| Adapter | Pages | What you get |
|---|---|---|
| `github` | Issues and pull requests on github.com | The description, then a "Comments" section with each comment quoted under its author and date. The author and date are those of the opening post. |
| `substack` | Notes on substack.com, and posts (`/p/...`) on Substack subdomains and custom domains | A note's text and images, without the rest of the feed; its author is the person who wrote it. A post's body without share buttons, subscribe forms and related-post embeds. |

Set `BuiltInSiteAdapters` to `false` to turn built-in adapters off.

To write your own:

snippet: sample_readability_site_adapter_class

Register adapters in `SiteAdapters`. They are tried in order before content scoring, then the
built-in ones, and the first that returns a result supplies the content:

snippet: sample_readability_site_adapter

Return `null` for pages the adapter does not handle, usually after checking `context.Url`. The
content can be an element of the page, or one you build with `context.Document.CreateElement`.
`SiteContent` can also replace the title, author, date, description, site name and image when the
adapter knows them better than the page's tags.

Adapter content skips the generic removal passes. Scripts and styles are still removed, links and
images are still made absolute, and `HeadingOffset`, `OnBeforeConvert`, `RewriteAssetUrl` and
front matter still apply. `Source` is `SiteAdapter` and `SiteAdapter` names the adapter.
`ContentSelector`, when set, takes precedence and adapters are not tried. Adapters can be called
from several threads at once, so keep them stateless.

## Diagnostics

Turn on `Diagnostics` to see which element was chosen as the content and every element removed,
with the pass that removed it and why. Attach this to a bug report and the cause is usually obvious.

snippet: sample_readability_diagnostics

`Diagnostics.Attempts` also lists the runs made: when too little text survives, extraction runs
again with gentler settings and keeps the result only if it recovers substantially more.
