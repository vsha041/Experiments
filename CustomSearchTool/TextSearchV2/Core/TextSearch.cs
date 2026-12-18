using System.Buffers;
using System.Text;

namespace TextSearchV2;

public record Scan(bool Matches, long Count, bool Binary = false);
public record Preview(string Text, List<Hit> Hits, string Notice);

public static class TextSearch
{
    public const int HitLimit = 50_000;
    public const int PreviewBytes = 8 * 1024 * 1024;

    private static FileStream Open(string path) => new(path, FileMode.Open, FileAccess.Read,
        FileShare.ReadWrite | FileShare.Delete, 1, FileOptions.SequentialScan);

    public static Scan File(string path, Expression expr, bool sameLine,
        ManualResetEventSlim gate, CancellationToken token)
    {
        using var stream = Open(path);
        using var reader = new StreamReader(stream, Encoding.UTF8, true, 4096);
        return Read(reader, expr, sameLine, null, gate, token);
    }

    public static Preview Load(string path, Expression? expr, bool sameLine, CancellationToken token)
    {
        using var stream = Open(path);
        if (stream.Length > PreviewBytes) return new("", [], "Over 8 MB. Open in your external editor to view this file.");
        using var reader = new StreamReader(stream, Encoding.UTF8, true, 16 * 1024);
        var text = reader.ReadToEnd();
        token.ThrowIfCancellationRequested();
        var hits = new List<Hit>();
        using var source = new StringReader(text);
        var result = Read(source, expr, sameLine, hits, null, token);
        if (result.Binary) return new("", [], "Binary or unsupported encoding. No text preview.");
        if (!result.Matches) return new(text, [], "This file no longer matches the search.");
        hits.Sort((a, b) => a.Line == b.Line ? a.Column.CompareTo(b.Column) : a.Line.CompareTo(b.Line));
        return new(text, hits, result.Count > HitLimit ? $"Navigation limited to {HitLimit:N0} hits." : "");
    }

    private static Scan Read(TextReader reader, Expression? expr, bool sameLine, List<Hit>? hits,
        ManualResetEventSlim? gate, CancellationToken token)
    {
        bool[] flags = new bool[expr?.Count ?? 0], seen = new bool[flags.Length];
        bool anyLine = false;
        long count = 0;
        int lineNo = 0;
        // Bound memory on newline-free inputs and check binary content before building long strings.
        const int blockSize = 8192;
        const int maxLineChars = 16 * 1024 * 1024;
        var buffer = ArrayPool<char>.Shared.Rent(blockSize);
        StringBuilder? partial = null;
        bool previousCr = false;
        try
        {
            int read;
            while ((read = reader.Read(buffer, 0, blockSize)) > 0)
            {
                token.ThrowIfCancellationRequested();
                gate?.Wait(token);
                var block = buffer.AsSpan(0, read);
                if (block.IndexOfAnyInRange('\0', '\b') >= 0 || block.Contains('\uFFFD'))
                    return new(false, 0, true);
                if (expr is null) continue;
                if (previousCr && block[0] == '\n') block = block[1..];
                previousCr = buffer[read - 1] == '\r';
                while (!block.IsEmpty)
                {
                    int end = block.IndexOfAny('\r', '\n');
                    int length = end < 0 ? block.Length : end;
                    if ((partial?.Length ?? 0) + length > maxLineChars)
                        throw new IOException("A text line exceeded the 16 million character limit.");
                    if (end < 0)
                    {
                        (partial ??= new StringBuilder()).Append(block);
                        break;
                    }
                    Process(partial == null ? block[..end].ToString() : partial.Append(block[..end]).ToString());
                    partial = null;
                    bool crlf = block[end] == '\r' && end + 1 < block.Length && block[end + 1] == '\n';
                    block = block[(end + (crlf ? 2 : 1))..];
                }
            }
            if (partial is not null) Process(partial.ToString());
        }
        finally { ArrayPool<char>.Shared.Return(buffer); }
        return new(expr is null || (sameLine ? anyLine : expr.Accepts(seen)), count);

        void Process(string line)
        {
            token.ThrowIfCancellationRequested();
            gate?.Wait(token);
            lineNo++;
            expr!.Check(line, flags);
            if (sameLine)
            {
                if (!expr.Accepts(flags)) return;
                anyLine = true;
            }
            else
            {
                for (int i = 0; i < flags.Length; i++) seen[i] |= flags[i];
            }
            count += expr.Collect(line, lineNo, flags, hits, token);
        }
    }
}
