using System.Text;
using System.Text.RegularExpressions;

namespace TextSearchV2;

public enum MatchMode { Wildcards, PlainText, WholeWord, Regex, Boolean }

public sealed record Query(
    string Roots = "", string Names = "*", string Content = "", string Exclusions = "",
    MatchMode NameMode = MatchMode.Wildcards, MatchMode ContentMode = MatchMode.PlainText,
    bool NameCase = false, bool ContentCase = false, bool Recursive = true, bool SameLine = false);

public readonly record struct Hit(int Line, int Column, int Length);

public sealed class Expression
{
    private readonly List<Term> terms = [];
    private readonly Func<bool[], bool> evaluate;
    private readonly HashSet<int> positive = [];
    private readonly bool sensitive;
    public int Count => terms.Count;

    private sealed class Term(string value, bool sensitive, Regex? regex)
    {
        private readonly StringComparison comparison = sensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        public bool Matches(string text) => regex?.IsMatch(text) ?? text.Contains(value, comparison);

        public long Collect(string line, int number, List<Hit>? hits, CancellationToken token)
        {
            long count = 0;
            if (regex is not null)
            {
                foreach (var match in regex.EnumerateMatches(line))
                {
                    token.ThrowIfCancellationRequested();
                    if (hits?.Count < TextSearch.HitLimit) hits.Add(new(number, match.Index + 1, match.Length));
                    count++;
                }
            }
            else
            {
                int at = 0;
                while ((at = line.IndexOf(value, at, comparison)) >= 0)
                {
                    token.ThrowIfCancellationRequested();
                    if (hits?.Count < TextSearch.HitLimit) hits.Add(new(number, at + 1, value.Length));
                    at += value.Length;
                    count++;
                }
            }
            return count;
        }
    }

    public static Regex Pattern(string pattern, bool sensitive) => new(pattern,
        RegexOptions.CultureInvariant | (sensitive ? RegexOptions.None : RegexOptions.IgnoreCase),
        TimeSpan.FromMilliseconds(500));

    public static string Glob(string mask) => Regex.Escape(mask).Replace(@"\*", ".*").Replace(@"\?", ".");
    public static string[] Parts(string list) => list.Split([';', '\r', '\n'], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

    public Expression(string value, MatchMode mode, bool sensitive)
    {
        this.sensitive = sensitive;
        if (value.Length == 0) throw new ArgumentException("Please enter a search term.");
        if (mode == MatchMode.Boolean)
        {
            var parser = new BooleanParser(value, this);
            evaluate = parser.Parse();
        }
        else if (mode == MatchMode.Wildcards)
        {
            var patterns = Parts(value);
            if (patterns.Length == 0) throw new ArgumentException("Enter a filename pattern.");
            foreach (var part in patterns)
            {
                int prefix = part.StartsWith('!') ? 1 : part.StartsWith("NOT:", StringComparison.OrdinalIgnoreCase) ? 4 : 0;
                var mask = part[prefix..];
                if (mask.Length == 0) throw new ArgumentException("Enter a pattern after the exclusion prefix.");
                Add(mask, prefix == 0, Pattern(@"\A" + Glob(mask) + @"\z", sensitive));
            }
            evaluate = flags =>
            {
                bool included = positive.Count == 0;
                for (int i = 0; i < flags.Length; i++)
                    if (flags[i])
                    {
                        if (!positive.Contains(i)) return false;
                        included = true;
                    }
                return included;
            };
        }
        else
        {
            var regex = mode switch
            {
                MatchMode.Regex => Pattern(value, sensitive),
                MatchMode.WholeWord => Pattern(@"(?<!\w)" + Regex.Escape(value) + @"(?!\w)", sensitive),
                _ => null
            };
            evaluate = Add(value, true, regex);
        }
    }

    private Func<bool[], bool> Add(string value, bool include, Regex? regex = null)
    {
        int index = terms.Count;
        terms.Add(new Term(value, sensitive, regex));
        if (include) positive.Add(index);
        return flags => flags[index];
    }

    public bool IsMatch(string text)
    {
        if (Count == 1 && positive.Count == 1) return terms[0].Matches(text);
        var flags = new bool[Count];
        Check(text, flags);
        return evaluate(flags);
    }

    public void Check(string text, bool[] flags)
    {
        for (int i = 0; i < Count; i++) flags[i] = terms[i].Matches(text);
    }

    public bool Accepts(bool[] flags) => evaluate(flags);

    public long Collect(string text, int line, bool[] flags, List<Hit>? hits, CancellationToken token)
    {
        long count = 0;
        foreach (int i in positive)
            if (flags[i]) count += terms[i].Collect(text, line, hits, token);
        return count;
    }

    // NOT binds tighter than AND (including adjacent terms), then OR.
    private sealed class BooleanParser
    {
        private readonly List<(string Kind, string Value)> tokens = [];
        private readonly Expression owner;
        private readonly Dictionary<string, int> indices;
        private int position;
        private string Current => tokens[position].Kind;

        public BooleanParser(string input, Expression owner)
        {
            this.owner = owner;
            indices = new(owner.sensitive ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase);
            int i = 0;
            while (i < input.Length)
            {
                if (char.IsWhiteSpace(input[i])) { i++; continue; }
                if (tokens.Count >= 256) throw new ArgumentException("Use at most 256 Boolean tokens.");
                if (input[i] is '(' or ')') tokens.Add((input[i++].ToString(), ""));
                else if (input[i] == '"')
                {
                    var word = new StringBuilder();
                    i++;
                    while (i < input.Length && input[i] != '"')
                    {
                        if (input[i] == '\\' && i + 1 < input.Length && input[i + 1] == '"') i++;
                        word.Append(input[i++]);
                    }
                    if (i == input.Length || word.Length == 0) throw new ArgumentException("Check the quotes in the Boolean expression.");
                    i++;
                    tokens.Add(("term", word.ToString()));
                }
                else
                {
                    int start = i++;
                    while (i < input.Length && !char.IsWhiteSpace(input[i]) && input[i] is not ('(' or ')' or '"')) i++;
                    var word = input[start..i];
                    tokens.Add((word is "AND" or "OR" or "NOT" ? word : "term", word));
                }
            }
            tokens.Add(("end", ""));
        }

        public Func<bool[], bool> Parse()
        {
            var result = Or(false);
            if (Current != "end") throw new ArgumentException("Unexpected closing parenthesis.");
            return result;
        }

        private Func<bool[], bool> Or(bool negative)
        {
            var result = And(negative);
            while (Current == "OR")
            {
                position++;
                var left = result;
                var right = And(negative);
                result = f => left(f) || right(f);
            }
            return result;
        }

        private Func<bool[], bool> And(bool negative)
        {
            var result = Factor(negative);
            while (Current is "AND" or "term" or "NOT" or "(")
            {
                if (Current == "AND") position++;
                var left = result;
                var right = Factor(negative);
                result = f => left(f) && right(f);
            }
            return result;
        }

        private Func<bool[], bool> Factor(bool negative)
        {
            if (Current == "NOT")
            {
                position++;
                var inner = Factor(!negative);
                return f => !inner(f);
            }
            if (Current == "(")
            {
                position++;
                var inner = Or(negative);
                if (Current != ")") throw new ArgumentException("Missing closing parenthesis.");
                position++;
                return inner;
            }
            if (Current != "term") throw new ArgumentException("Expected a word or phrase in the Boolean expression.");
            var word = tokens[position++].Value;
            if (!indices.TryGetValue(word, out int index))
            {
                indices.Add(word, owner.Count);
                return owner.Add(word, !negative);
            }
            if (!negative) owner.positive.Add(index);
            return flags => flags[index];
        }
    }
}
