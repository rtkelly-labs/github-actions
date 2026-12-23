namespace EstateActions;

/// <summary>
/// <c>release-draft</c>: one draft GitHub Release for a tag, at a commit, before anything is staged. A draft creates no
/// tag. Any existing release for the tag (draft or published) fails the step: a run already got that far and may have
/// staged the version, and GitHub would accept a second draft for the same tag without complaint.
/// </summary>
internal sealed class ReleaseDraft(GitHubApi github, IActionHost host, Func<TimeSpan, CancellationToken, Task> delay)
{
    /// <summary>The release list shows a new draft only seconds after it is made: wait up to 12 x 5s for our own.</summary>
    public const int ListAttempts = 12;

    public static readonly TimeSpan ListInterval = TimeSpan.FromSeconds(5);

    public async Task<int> RunAsync(CancellationToken ct)
    {
        var tag = host.Require("RELEASE_TAG");
        ReleaseNames.ParseTag(tag);
        var sha = host.Require("RELEASE_SHA");
        if (!ReleaseNames.CommitSha().IsMatch(sha))
            throw new ActionFailure($"the commit '{sha}' isn't a 40-character lowercase sha.");
        var title = host.Require("RELEASE_TITLE");
        var notes = host.Get("RELEASE_NOTES") ?? "";
        var prerelease = host.RequireBool("RELEASE_PRERELEASE");

        var existing = await ReleasesFor(tag, ct).ConfigureAwait(false);
        if (existing.Count > 0)
            throw new ActionFailure($"{tag} already has a release: {Describe(existing)}. Finalize or delete it (release-finalize) before releasing again.");

        var created = await github.CreateReleaseAsync(
            new CreateReleaseRequest(tag, sha, title, notes, Draft: true, prerelease), ct).ConfigureAwait(false);
        try
        {
            await Settle(created, tag, ct).ConfigureAwait(false);
        }
        catch
        {
            await TakeBack(created.Id, tag).ConfigureAwait(false);
            throw;
        }
        host.Report($"- Drafted `{tag}` at `{sha}`.");
        return 0;
    }

    /// <summary>Returns once the new draft is listed as the tag's only release; throws if that can't be shown.</summary>
    private async Task Settle(Release created, string tag, CancellationToken ct)
    {
        if (created.TagName != tag)
            throw new ActionFailure($"GitHub created the draft as {created.TagName}, not {tag}.");
        host.Output("release-id", created.Id.ToString(System.Globalization.CultureInfo.InvariantCulture));

        // The check above can miss a draft made at the same time. Wait until this draft is listed; then it must be the
        // tag's only release, or this run takes its own draft back. Two racing runs that both see both both back out.
        List<Release> listed = [];
        for (var attempt = 0; attempt < ListAttempts; attempt++)
        {
            listed = await ReleasesFor(tag, ct).ConfigureAwait(false);
            if (listed.Exists(r => r.Id == created.Id))
                break;
            await delay(ListInterval, ct).ConfigureAwait(false);
        }
        if (!listed.Exists(r => r.Id == created.Id))
            throw new ActionFailure($"the draft {created.Id} for {tag} never appeared in the release list.");
        if (listed.Count != 1)
            throw new ActionFailure($"{tag} has more than one release ({Describe(listed)}); backing out this run's draft {created.Id}.");
    }

    /// <summary>
    /// Deletes this run's own draft after a failure. Left behind, it would block every later run for the tag, or sit
    /// beside a racing run's draft. A failed delete is reported without hiding the failure that led here.
    /// </summary>
    private async Task TakeBack(long id, string tag)
    {
        try
        {
            // Not the run's token: a cancelled run must still clean up. The client's own timeout bounds this.
            await github.DeleteReleaseAsync(id, CancellationToken.None).ConfigureAwait(false);
            host.Info($"Deleted this run's draft {id} for {tag}.");
        }
        catch (Exception e) when (e is GitHubApiException or HttpRequestException or TaskCanceledException)
        {
            host.Error($"the draft {id} for {tag} may be left behind; delete it before releasing again: {e.Message}");
        }
    }

    private async Task<List<Release>> ReleasesFor(string tag, CancellationToken ct) =>
        (await github.ListReleasesAsync(ct).ConfigureAwait(false)).FindAll(r => r.TagName == tag);

    private static string Describe(List<Release> releases) => string.Join(";", releases.Select(r => r.Describe()));
}
