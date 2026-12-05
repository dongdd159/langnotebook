# Sample data

`sample-data.json` is a backup file with realistic test data for every page:

| What | Amount |
|---|---|
| Notebooks | 4: Japanese N3, English IELTS, Korean Beginner, Spanish travel (archived) |
| Vocabulary | 60 words across all four stages (New, Learning, Young, Mature), about a third due now, some starred, one suspended |
| Grammar | 13 patterns with examples, common mistakes and levels |
| Writing | 17 prompts (all five levels, four notebooks, one without suggested words, one with a 600-word target) and 27 articles: 18 finished and 9 drafts, covering every score band (38, 52, 63–82, 91), the longest about 380 words |
| Writing: AI reviews | 7 saved reviews: edits accepted and skipped, edits still pending, 2 suggestions left out, a review with no edits, and one **out of date** (the article changed after the review) |
| Writing: edge cases | An article with no title, an empty draft, a one-word draft, special characters (`<script>`, quotes, emoji, Vietnamese), Japanese, Korean and Spanish text, an article 10 weeks old, and some written today and yesterday so the weekly goal bar moves |
| Review history | ~1,500 reviews over the last 12 weeks, a 12-day streak and 18 of 30 reviews done today |
| Settings | Daily goal 30, weekly writing goal 1,500 words |

## Load it

1. Run the app and open **Settings › Backup & data**.
2. Tick **Clear existing data before importing**. Without it, the sample notebooks are added next to yours.
3. Choose `samples/sample-data.json`.

## Refresh the dates

Dates are relative to when the file was generated, so cards stop being “due today” after a while.
Generate a fresh copy before testing:

```bash
python3 tools/generate_sample_data.py
```

Use `--seed <n>` for a different review history or `-o <path>` to write somewhere else.
