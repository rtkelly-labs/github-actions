# Sizing: three dimensions and file-type weights

For each included file, sum additions + deletions and changed Unicode characters.
Characters exclude diff markers, context, and line endings; replacements count
both old and new content. Verify patch hunk lengths and GitHub's line counts.
An absent/truncated patch is unknown, never zero. Pure renames still count as
files. Binary files with zero textual changes contribute file breadth, not text.
GitHub can return deletion/addition entries for one replaced path: those entries
are combined, preserving both changes while counting one unique file.

Weights are explicit hundredths, versioned in `heuristic.py`:

| File type | Weight |
| --- | ---: |
| Source, tests, configuration, binary/unknown files | 1.00 |
| GitHub workflow YAML | 1.25 |
| Styles and SVG | 0.75 |
| Documentation | 0.50 |
| Tabular data, snapshots, and explicitly vendored paths | 0.25 |
| Known lockfiles and explicit generated/minified suffixes | 0.00 |

Classification follows ordered rules on paths and extensions; no content inference.
Minified files with explicit `.min.js`/`.min.css` names are excluded as generated;
a long line in normal source still contributes its full character count.
Tests retain full weight. Unknown files retain full weight.
There is no broad exclusion for a directory named `generated`.
Vendored paths (`vendor`, `vendors`, `third_party`, `third-party`) retain a quarter
weight rather than disappearing. The v2 refinement follows an outlier sample
that exposed imported three.js sources and the initially missing `paket.lock`.

Multiply each file's lines, file contribution, and characters by its type weight.
All scoring arithmetic uses integers in hundredths. Determine each dimension's
band independently, then choose the **largest band**. Low LOC cannot cancel high
file breadth, and few lines cannot hide a large character count.

| Size | Weighted lines, up to | Weighted files, up to | Weighted characters, up to |
| --- | ---: | ---: | ---: |
| XS | 9 | 1 | 499 |
| S | 29 | 3 | 1,499 |
| M | 99 | 7 | 4,999 |
| L | 499 | 15 | 24,999 |
| XL | 999 | 30 | 49,999 |
| XXL | Above XL | Above XL | Above XL |

These inclusive limits are initial policy choices, not validated predictions of
review time or correctness. Reports show raw totals, excluded paths, weighted
dimensions, and each band. Missing included patches produce a lower-bound size
and incomplete assessment. A large size alone never invents a split judgment.

Prior art: [`noqcks/pull-request-size`](https://github.com/noqcks/pull-request-size)
uses the familiar six T-shirt names and changed-line scale.
[`kvokka/pr-size-labeler`](https://github.com/kvokka/pr-size-labeler) combines line
and symbol dimensions using the larger eligible size. This implementation adds
file breadth and explicit file-type weights. Character/file cutoffs and weights
are this project's initial policy, not copied empirical findings.

Optional trusted JSON policy supports `line_limits`, `file_limits`,
`character_limits` (five increasing inclusive positive integer limits each),
`excluded` (case-sensitive fnmatch globs), `components`, and `context`.
Components/context are evidence for your agent; they do not alter scores.
Policy changes affect the evidence key. Never read privileged policy from a PR
checkout. No generated-file exclusions are inferred from a PR's `.gitattributes`.

