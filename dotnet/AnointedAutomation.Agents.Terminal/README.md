# AnointedAutomation.Agents.Terminal

Jesus is King ✝️

Dependency-free building blocks for driving terminal coding-agent CLIs from .NET. Targets net10.0, needs only the BCL (and the `tmux` program for `TmuxSession`). The package has no logging and no product-specific screen text: callers bring their own logger and their own "ready" or "rate limited" matchers.

```
dotnet add package AnointedAutomation.Agents.Terminal
```

## TmuxSession

Runs one program in a detached tmux session on its own tmux server socket. The program and the tmux processes get ONLY the environment you pass, so a CLI never inherits the host's secrets. Failures throw `TmuxSessionGoneException` (the session or server is gone) or `TmuxCommandException` (any other non-zero exit).

```csharp
IReadOnlyDictionary<string, string> environment = new Dictionary<string, string>
{
    { "PATH", "/usr/local/bin:/usr/bin:/bin" },
    { "HOME", "/work/pod-1" },
    { "TERM", "xterm-256color" }
};
TmuxSession session = await TmuxSession.StartAsync(
    "pod-1", "/work/pod-1/repo", new[] { "my-agent-cli" }, environment, cancellationToken);
await session.SendTextAsync("fix issue 12", cancellationToken);
string screen = await session.CapturePaneAsync(false, cancellationToken);
bool alive = await session.IsAliveAsync(cancellationToken);
await session.KillAsync(cancellationToken);
```

## TmuxErrors

```csharp
bool gone = TmuxErrors.IsSessionGone("no server running on /tmp/tmux-1000/pod-1");
```

## AnsiScreen

```csharp
string plain = AnsiScreen.StripAnsi(screenWithEscapes);
string lastPart = AnsiScreen.Tail(plain, 2000);
string safe = AnsiScreen.Redact("token ghp_abc123", new[] { "ghp_", "github_pat_" }); // token ghp_[REDACTED]
```

## ReviewVerdictParser

Reads a cloud review body: the first non-blank line holds `review: approved` or `changes requested`, and a `sha=<7 to 40 hex>` marker names the judged commit.

```csharp
ReviewVerdict? verdict = ReviewVerdictParser.LatestForHead(reviewBodiesOldestFirst, headSha);
```

## CommitAttribution

```csharp
bool dirty = CommitAttribution.HasAttribution(gitLogOutput);
string clean = CommitAttribution.Strip(commitMessage); // drops "Generated with/by ..." and "Co-authored-by: ..." lines
```

## IssueQueue

Orders issues by type (security, bug, other, documentation), then severity (`severity:critical` or `sev-1` first), then oldest.

```csharp
IReadOnlyList<QueueIssue> next = IssueQueue.Order(openIssues, new[] { "on-hold" });
```
