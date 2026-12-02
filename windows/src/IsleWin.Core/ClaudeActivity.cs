using System.Text;

namespace IsleWin.Core;

/// A tool call as one friendly line for the Claude face: "Editing App.cs", "Running dotnet", "Searching “Foo”".
/// Port of Isle's ClaudeActivity. The target is narrowed so the island never shows a whole path or command
/// line: a file's name, a command's program, a URL's host.
public static class ClaudeActivity
{
    /// What the hook cuts a status target to (HookHandler). A target this long may have lost its end.
    public const int TargetCap = 120;

    enum Family { Edit, Read, Run, Search, Web, Delegate, Plan, Other }

    static Family Of(string tool) => tool switch
    {
        "Edit" or "MultiEdit" or "Write" or "NotebookEdit" => Family.Edit,
        "Read" => Family.Read,
        "Bash" or "BashOutput" or "KillShell" or "PowerShell" => Family.Run,
        "Grep" or "Glob" => Family.Search,
        "WebFetch" or "WebSearch" => Family.Web,
        "Task" or "Agent" => Family.Delegate,
        "TodoWrite" => Family.Plan,
        _ => Family.Other,
    };

    /// "Editing App.cs", "Running dotnet", "Searching “Foo”"; null when no tool has been reported.
    public static string? Phrase(string? tool, string? target)
    {
        if (string.IsNullOrEmpty(tool)) return null;
        var f = Of(tool);
        var t = string.IsNullOrEmpty(target) ? null : Shown(f, tool, target);
        return f switch
        {
            Family.Edit => "Editing " + (t ?? "a file"),
            Family.Read => "Reading " + (t ?? "a file"),
            Family.Run => t != null ? "Running " + t : "Running a command",
            Family.Search => t != null ? $"Searching “{t}”" : "Searching",
            Family.Web => t != null ? "Browsing " + t : "Browsing the web",
            Family.Delegate => "Delegating a task",
            Family.Plan => "Updating the plan",
            // an MCP tool by its own name, not "mcp__server__tool" and whatever its input held
            _ when tool.StartsWith("mcp__", StringComparison.Ordinal) => "Using " + tool[(tool.LastIndexOf("__", StringComparison.Ordinal) + 2)..].Replace('_', ' '),
            _ => t != null ? $"{tool} {t}" : tool,
        };
    }

    static string? Shown(Family f, string tool, string target) => f switch
    {
        Family.Edit or Family.Read => FileName(target),
        Family.Run => Program(target, powershell: tool == "PowerShell"),
        Family.Web => Host(target) ?? target,
        _ => target,
    };

    /// A path's file name; null when the path was cut short, since the name is the part that was lost.
    static string? FileName(string path)
    {
        if (path.Length >= TargetCap) return null;
        var p = path.TrimEnd('\\', '/');
        var name = p[(p.LastIndexOfAny(['\\', '/']) + 1)..];
        return name.Length > 0 ? name : null;
    }

    static string? Host(string s) =>
        Uri.TryCreate(s, UriKind.Absolute, out var u) && u.Host.Length > 0 ? (u.Host.StartsWith("www.", StringComparison.Ordinal) ? u.Host[4..] : u.Host) : null;

    // ---- a command's program ----

    /// Words that only set up the command after them: they change the folder or the environment, or open a
    /// loop (`for f in *.json` runs nothing; its body, after `do`, does).
    static readonly HashSet<string> Setup = new(StringComparer.OrdinalIgnoreCase)
        { "cd", "pushd", "popd", "export", "unset", "set", "Set-Location", "sl", "Push-Location", "Pop-Location", "for", "foreach" };
    /// Words that run the command after them: the program is further on.
    static readonly HashSet<string> Wrappers = new(StringComparer.Ordinal) { "env", "sudo", "time", "nohup", "command", "exec" };
    /// Reserved words a shell reads before a command.
    static readonly HashSet<string> Keywords = new(StringComparer.OrdinalIgnoreCase)
        { "!", "{", "}", "if", "then", "elif", "else", "while", "until", "do", "try" };
    static readonly HashSet<string> SudoValued = new(StringComparer.Ordinal) { "-u", "-g", "-C", "-h", "-p", "-U" };

    readonly record struct Word(string Text, bool Ended);

    /// The program a command line runs, read roughly the way a shell starts it: past `NAME=value` assignments,
    /// whole `cd …` / `export …` / PowerShell `$x = …` segments, and through env / sudo / time / nohup / command /
    /// exec, to the first word of the first segment left, de-pathed (`/usr/bin/git` is `git`, `C:\tools\foo.exe`
    /// is `foo`). Null unless that word is a plain name that ends before the text does: a word that runs into a
    /// cut target may itself be cut. Not a shell parser; it only has to name the program or decline to.
    public static string? Program(string command, bool powershell = false)
    {
        bool mayBeCut = command.Length >= TargetCap;
        foreach (var seg in Segments(command, powershell ? '`' : '\\'))
        {
            int i = 0;
            while (i < seg.Count)
            {
                var w = seg[i].Text;
                if (Keywords.Contains(w) || IsAssignment(w)) { i++; continue; }
                if (!Wrappers.Contains(w) || (w == "command" && i + 1 < seg.Count && seg[i + 1].Text is "-v" or "-V")) break;
                i++; // the wrapper's own options, and env's assignments
                while (i < seg.Count && (seg[i].Text.StartsWith('-') || IsAssignment(seg[i].Text)))
                    i += w == "sudo" && SudoValued.Contains(seg[i].Text) ? 2 : 1;
            }
            if (i >= seg.Count) continue;
            var word = seg[i];
            if (Setup.Contains(word.Text) || word.Text.StartsWith('$')) continue;
            if (!word.Ended && mayBeCut) return null;
            return PlainName(word.Text);
        }
        return null;
    }

    /// The command's words, segment by segment (`;` `&` `|` `(` `)` and newlines end one), quotes taken off.
    static List<List<Word>> Segments(string command, char escape)
    {
        var segs = new List<List<Word>>();
        var words = new List<Word>();
        var cur = new StringBuilder();
        bool inWord = false, escaped = false, comment = false;
        char quote = '\0';
        void EndWord() { if (inWord) words.Add(new(cur.ToString(), true)); cur.Clear(); inWord = false; }
        void EndSegment() { EndWord(); if (words.Count > 0) segs.Add(words); words = new(); }

        foreach (var ch in command)
        {
            if (comment) { if (ch == '\n') { comment = false; EndSegment(); } continue; }
            if (escaped) { cur.Append(ch); inWord = true; escaped = false; continue; }
            if (quote != '\0') { if (ch == quote) quote = '\0'; else cur.Append(ch); continue; }
            if (ch == escape) escaped = true;
            else if (ch is '\'' or '"') { quote = ch; inWord = true; }
            else if (ch is ' ' or '\t') EndWord();
            else if (ch is ';' or '&' or '|' or '(' or ')' or '\n' or '\r') EndSegment();
            else if (ch == '#' && !inWord) comment = true;
            else { cur.Append(ch); inWord = true; }
        }
        // the last word ran into the end of the text, so nothing vouches that it's whole
        if (inWord) words.Add(new(cur.ToString(), false));
        if (words.Count > 0) segs.Add(words);
        return segs;
    }

    /// `NAME=value`, with a shell variable's name.
    static bool IsAssignment(string w)
    {
        int eq = w.IndexOf('=');
        if (eq <= 0 || !(char.IsAsciiLetter(w[0]) || w[0] == '_')) return false;
        for (int i = 1; i < eq; i++) if (!(char.IsAsciiLetterOrDigit(w[i]) || w[i] == '_')) return false;
        return true;
    }

    /// The word's file name without ".exe", when the word is a plain path or name: never an option, a
    /// variable, a glob or a substitution.
    static string? PlainName(string word)
    {
        foreach (var c in word) if (!(char.IsLetterOrDigit(c) || "._+-@/~\\: ".Contains(c))) return null;
        var name = word[(word.LastIndexOfAny(['\\', '/']) + 1)..];
        if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) name = name[..^4];
        if (name.Length == 0 || name is "." or ".." or "~" || name.StartsWith('-') || name.Contains(':')) return null;
        return name;
    }
}
