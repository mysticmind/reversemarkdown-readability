# Steering and diagnostics

The heuristics fit most article pages. When a page comes out wrong, these options take over.

`ContentSelector` names the content element outright, skipping scoring:

snippet: sample_readability_contentselector

`RemoveSelectors` removes more, and `KeepSelectors` protects elements from every removal pass:

snippet: sample_readability_removekeep

Each removal pass can also be switched off on its own: `RemoveHiddenElements`,
`RemoveExactSelectors`, `RemovePartialSelectors` and `RemoveLowScoring`, as well as
`RemoveTitleHeading` and `RemoveImages`.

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

## Diagnostics

Turn on `Diagnostics` to see which element was chosen as the content and every element removed,
with the pass that removed it and why. Attach this to a bug report and the cause is usually obvious.

snippet: sample_readability_diagnostics

`Diagnostics.Attempts` also lists the runs made: when too little text survives, extraction runs
again with gentler settings and keeps the result only if it recovers substantially more.
