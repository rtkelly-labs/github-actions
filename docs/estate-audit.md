# Estate audit and offline replay

The audit scores pull requests across the estate offline, with the same sizing rules the action uses ([sizing](sizing.md)).


```console
uv sync --locked
PYTHONPATH=src uv run python -m estate_actions.audit --states all --output temp/audit
PYTHONPATH=src uv run python -m estate_actions.presentation temp/audit/snapshot.json --output temp/presentation
```

Gather uses `GH_TOKEN`, falling back to `gh auth token`, and enumerates accessible
personal `rtkelly13`, `Resultful`, and `rtkelly-labs` repositories, including private,
archived, and fork repositories. It paginates all open/closed/merged PRs. Explicit
`--owners` and `--states open` narrow the selection. No labels, comments, branches,
or repository settings are changed by the audit.

Outputs: coverage ledger, frozen snapshot, cached fingerprinted PR packets, then
`pr-scores.csv`, `scores.json`, and `distribution.md` from offline presentation.
CSV records raw/weighted dimensions, per-type contributions, size, completeness,
source refs and current native `in_stack`, stack number/ID/size. There is no
stack inference from branch names/bases and no attempt to reconstruct past stacks.
`review_score` is the maximum dimension normalized to its M-band upper bound;
1 means at the M ceiling in the limiting dimension, not a probability of defects.

Keep full estate snapshots/CSVs local: they can contain private repository metadata
and source patches. The public test CSV uses only public PR measurements with
category-preserving path aliases and no source content.
