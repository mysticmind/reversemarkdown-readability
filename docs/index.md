---
layout: home

hero:
  # <wbr> lets the name break after the dot instead of mid-word on narrow screens.
  name: ReverseMarkdown.<wbr>Readability
  tagline: The article, not the page. Reader-mode main-content extraction for .NET that gives you a web page's article as clean Markdown, with its title, author and date.
  image:
    src: /logo.png
    alt: ReverseMarkdown.Readability
  actions:
    - theme: brand
      text: Get Started
      link: /guide/getting-started
    - theme: alt
      text: View on GitHub
      link: https://github.com/mysticmind/reversemarkdown-readability
    - theme: alt
      text: ReverseMarkdown
      link: https://mysticmind.github.io/reversemarkdown-net/

features:
  - title: Clean Markdown
    details: Navigation, cookie banners, sidebars, share bars and footers are removed; the article comes back as Markdown in any ReverseMarkdown flavor.
    link: /guide/getting-started
    linkText: Quick start
  - title: Metadata included
    details: Title, author, publication date, description, site name, language and lead image, read from OpenGraph, JSON-LD, meta tags and the page itself.
    link: /guide/metadata
    linkText: See the fields
  - title: Measured
    details: Tested against all 250 pages of Defuddle's test corpus. Each page's score is a baseline, and any drop fails the build.
    link: /guide/quality
    linkText: Quality and limitations
  - title: Explainable
    details: Diagnostics show the element chosen as the content and every element removed, with the pass that removed it and why.
    link: /guide/steering
    linkText: Steering and diagnostics
  - title: No network calls
    details: It takes HTML, not a URL. Fetching stays your choice, and extraction is synchronous, deterministic and safe on untrusted input.
    link: /guide/getting-started#fetching-a-page
    linkText: Fetching a page
  - title: Built on ReverseMarkdown
    details: The HTML to Markdown converter for .NET does the writing, so its flavors, configuration and preprocessing all apply. Trimming and Native AOT ready.
    link: https://mysticmind.github.io/reversemarkdown-net/
    linkText: ReverseMarkdown docs
---
