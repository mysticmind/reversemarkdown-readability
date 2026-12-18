# How it works

1. **Standardize.** Math, footnotes and code blocks from common generators are rewritten into
   shapes the converter reads, using the core
   [standardizing steps](https://mysticmind.github.io/reversemarkdown-net/preprocessing#standardizing-generator-markup): `StandardizeMath`,
   `StandardizeFootnotes` and `StandardizeCodeBlocks`.
2. **Choose the container.** Well-known content containers (`article`, `main`, `.entry-content`,
   classes named for an article body) are scored on their prose; without one, paragraphs vote for
   their parents. Listing pages and page-builder layouts that split an article across sections are
   recognized.
3. **Clean inside it.** Separate passes remove hidden elements, navigation and other clutter by
   role and class, blocks that score as boilerplate (link lists, "subscribe" boxes), and author
   blocks and datelines before the article.
4. **Normalize.** Lazy-loaded images get their real source, relative URLs become absolute, card
   links and heading permalinks are tidied, and whitespace is collapsed as a browser renders it.
5. **Convert** with the converter's flavor and options. Its own `Config.Preprocess` steps run on the
   extracted content.
