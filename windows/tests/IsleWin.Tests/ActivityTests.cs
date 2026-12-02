using IsleWin.Core;
using Xunit;

namespace IsleWin.Tests;

public class ActivityTests
{
    [Theory]
    [InlineData("Edit", @"C:\Users\me\isle-windows\src\App.cs", "Editing App.cs")]
    [InlineData("Write", "/home/me/notes.md", "Editing notes.md")]
    [InlineData("Read", null, "Reading a file")]
    [InlineData("Bash", "cd C:/Users/me/isle && dotnet build -v q", "Running dotnet")]
    [InlineData("Bash", "FOO=1 sudo -u root /usr/bin/git status", "Running git")]
    [InlineData("Bash", "echo $(whoami)", "Running echo")]
    [InlineData("Bash", "$HOME/x", "Running a command")]
    [InlineData("Bash", "cd ~/.isle/sessions 2>/dev/null && for f in *.json; do python -I -c \"import json\"", "Running python")]
    [InlineData("PowerShell", "foreach ($f in $files) { Get-Item $f }", "Running Get-Item")]
    [InlineData("PowerShell", @"Set-Location C:\proj; & ""C:\Program Files\dotnet\dotnet.exe"" test", "Running dotnet")]
    [InlineData("PowerShell", "$env:X = '1'; Get-ChildItem -Force", "Running Get-ChildItem")]
    [InlineData("Grep", "activeRect", "Searching “activeRect”")]
    [InlineData("WebFetch", "https://www.example.com/a/b", "Browsing example.com")]
    [InlineData("WebSearch", null, "Browsing the web")]
    [InlineData("Agent", "Find the bug", "Delegating a task")]
    [InlineData("TodoWrite", null, "Updating the plan")]
    [InlineData("mcp__claude_ai_Google_Drive__search_files", "anything", "Using search files")]
    [InlineData("Skill", "review", "Skill review")]
    public void Phrase_WordsTheCall(string tool, string? target, string expected) =>
        Assert.Equal(expected, ClaudeActivity.Phrase(tool, target));

    [Fact]
    public void Phrase_NoToolIsNull() => Assert.Null(ClaudeActivity.Phrase(null, "x"));

    [Fact]
    public void CutTarget_NeverShowsAPartName()
    {
        // the hook keeps the first 120 characters: a path's name, or a last word, may be the part that was lost
        var path = @"C:\" + new string('a', 110) + @"\LongFileName.cs";
        Assert.Equal("Editing a file", ClaudeActivity.Phrase("Edit", path[..ClaudeActivity.TargetCap]));
        var cmd = new string(' ', ClaudeActivity.TargetCap - 6) + "dotnet";
        Assert.Equal("Running a command", ClaudeActivity.Phrase("Bash", cmd));
    }
}

public class LimitCountdownTests
{
    static readonly DateTimeOffset Now = new(2026, 11, 16, 22, 58, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(30, "in under a minute")]
    [InlineData(60, "in 1m")]
    [InlineData(61, "in 2m")]           // rounded up: never zero before it's time
    [InlineData(3600, "in 1h")]
    [InlineData(2 * 3600 + 14 * 60, "in 2h 14m")]
    [InlineData(3 * 86400 + 2 * 3600, "in 3d 2h")]
    public void Countdown(int seconds, string expected) => Assert.Equal(expected, ClaudeText.Countdown(Now.AddSeconds(seconds), Now));

    [Fact]
    public void Countdown_EndsAtTheReset()
    {
        Assert.Null(ClaudeText.Countdown(Now, Now));
        var l = new UsageLimit("5-hour", "9:30pm", null, Now.AddHours(1));
        Assert.Equal("in 1h", l.CountdownAt(Now));
        Assert.StartsWith("Limit · ", l.IslandWordAt(Now));
        Assert.StartsWith("Resets ", l.DetailAt(Now));
        Assert.Null(l.CountdownAt(Now.AddHours(2)));
        Assert.Equal("Limit", l.IslandWordAt(Now.AddHours(2)));
        Assert.StartsWith("Reset at ", l.DetailAt(Now.AddHours(2)));
    }

    [Fact]
    public void Limit_WithoutAnExactReset_KeepsClaudesWords()
    {
        var l = ClaudeText.ParseLimit("You've hit your 5-hour limit · resets 9:30pm (America/Toronto)")!;
        Assert.Null(l.CountdownAt(Now));
        Assert.Equal("Limit", l.IslandWordAt(Now));
        Assert.Equal("Resets 9:30pm", l.DetailAt(Now));
    }

    [Fact]
    public void CurrentLimit_ReadsTheResetFromClaudeCodesRecord()
    {
        using var t = new Tmp();
        var f = Path.Combine(t.Dir, "t.jsonl");
        // the shape of a real record (Claude Code, Nov 2026), trimmed
        File.WriteAllText(f,
            """{"type":"user","message":{"role":"user","content":"go"}}""" + "\n" +
            """{"type":"assistant","message":{"role":"assistant","content":[{"type":"text","text":"You've hit your 5-hour limit · resets 9:30pm (America/Toronto)"}]},"apiError":"usage_limit_reached","apiErrorParams":{"rate_limit_info":{"resetsAt":1794882600,"rateLimitType":"five_hour"}},"quotaLimits":{"status":"rejected","resetsAt":1794882600,"rateLimitType":"five_hour"}}""" + "\n");
        var l = TranscriptReader.CurrentLimit(f)!;
        Assert.Equal("5-hour limit", l.Title);
        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(1794882600), l.ResetsAt);
        Assert.Equal("in 3h 32m", l.CountdownAt(Now)); // 9:30pm Toronto = 02:30Z the next day, 3h 32m after 22:58Z
    }
}
