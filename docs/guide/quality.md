# Quality and limitations

Extraction is tested against all 250 pages of Defuddle's own test corpus, comparing the words of
the extracted content and the metadata with Defuddle's expected output. Each page's score is kept
as a baseline, and any change that lowers one fails the build. The current mean content F1 is 96%.

## Limitations

- It works on HTML you pass in; it does not fetch pages.
- Site-specific layouts (social media posts, issue trackers, comment threads) are extracted with the
  general rules, which fit them less well than articles.
- The boilerplate phrases it recognizes ("subscribe to our", "all rights reserved") are English.
