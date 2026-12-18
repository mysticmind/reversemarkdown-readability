import { defineConfig } from 'vitepress'
import { fileURLToPath, URL } from 'node:url'
import { regionSnippetPlugin } from '@radarleaf/markdown-it-region-snippets'

// Repo root, so the snippet plugin can scan the samples project.
const rootDir = fileURLToPath(new URL('../..', import.meta.url))

// The core library's docs, linked from the nav and the pages.
const core = 'https://mysticmind.github.io/reversemarkdown-net'

// Deployed to GitHub Pages at https://mysticmind.github.io/reversemarkdown-readability/
export default defineConfig({
  title: 'ReverseMarkdown.Readability',
  description: 'Reader-mode main-content extraction for .NET: the article from any web page as clean Markdown.',
  base: '/reversemarkdown-readability/',
  lastUpdated: true,
  cleanUrls: true,
  // Architecture Decision Records live under docs/adr but are internal - not site pages.
  srcExclude: ['adr/**'],
  markdown: {
    // Expand `snippet: sample_*` markers from #region blocks in samples/*.cs so the docs
    // always show real, compiled source. https://www.npmjs.com/package/@radarleaf/markdown-it-region-snippets
    config(md) {
      md.use(regionSnippetPlugin, {
        rootDir,
        dirs: ['samples'],
        include: /^sample_/,
        syntax: 'snippet-colon',
        // Emit an anchor + "source" link under each snippet, pointing at the sample file on GitHub.
        urlPrefix: 'https://github.com/mysticmind/reversemarkdown-readability/blob/main',
      })
    },
  },
  head: [
    ['link', { rel: 'icon', href: '/reversemarkdown-readability/logo.png' }],
  ],
  themeConfig: {
    logo: '/logo.png',
    // The package name is long for a phone's nav bar: the prefix is hidden on small screens (custom.css).
    siteTitle: '<span class="title-prefix">ReverseMarkdown.</span>Readability',
    nav: [
      { text: 'Guide', link: '/guide/getting-started' },
      { text: 'Steering', link: '/guide/steering' },
      { text: 'Quality', link: '/guide/quality' },
      {
        text: 'ReverseMarkdown',
        items: [
          { text: 'Documentation', link: `${core}/` },
          { text: 'Flavors', link: `${core}/flavors/` },
          { text: 'Configuration', link: `${core}/configuration` },
          { text: 'HTML Preprocessing', link: `${core}/preprocessing` },
          { text: 'GitHub', link: 'https://github.com/mysticmind/reversemarkdown-net' },
          { text: 'NuGet', link: 'https://www.nuget.org/packages/ReverseMarkdown/' },
        ],
      },
      { text: 'NuGet', link: 'https://www.nuget.org/packages/ReverseMarkdown.Readability/' },
    ],
    sidebar: [
      {
        text: 'Guide',
        items: [
          { text: 'Getting Started', link: '/guide/getting-started' },
          { text: 'Metadata', link: '/guide/metadata' },
          { text: 'Steering and Diagnostics', link: '/guide/steering' },
          { text: 'How It Works', link: '/guide/how-it-works' },
        ],
      },
      {
        text: 'Reference',
        items: [
          { text: 'Coming from Readability or Defuddle', link: '/guide/comparison' },
          { text: 'Quality and Limitations', link: '/guide/quality' },
        ],
      },
      {
        text: 'ReverseMarkdown',
        items: [
          { text: 'Converter documentation', link: `${core}/` },
          { text: 'Flavors', link: `${core}/flavors/` },
          { text: 'Configuration', link: `${core}/configuration` },
          { text: 'HTML Preprocessing', link: `${core}/preprocessing` },
        ],
      },
    ],
    socialLinks: [
      { icon: 'github', link: 'https://github.com/mysticmind/reversemarkdown-readability' },
    ],
    search: { provider: 'local' },
    editLink: {
      pattern: 'https://github.com/mysticmind/reversemarkdown-readability/edit/main/docs/:path',
      text: 'Edit this page on GitHub',
    },
    footer: {
      message: 'Released under the MIT License. Built on <a href="https://github.com/mysticmind/reversemarkdown-net">ReverseMarkdown</a>.',
      copyright: 'Copyright © 2026 Babu Annamalai',
    },
  },
})
