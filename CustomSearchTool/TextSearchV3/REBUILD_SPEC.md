# TextSearchV3 · Standalone rebuild specification

**Purpose.** Recreate one Windows desktop application from an empty directory. This document contains the complete brief, project layout, UI measurements, algorithms, data formats, test inputs and release checks. All paths below are relative to the new project root unless marked otherwise. No other application, source tree, screenshot or conversation is needed.

## 1. Prompt for the implementing model

> Build **TextSearchV3** from scratch in the writable project folder assigned to you. Read this whole document before starting. Implement each stage below, including the tests, help, documentation and portable ZIP. Produce working files and run the checks. A plan alone is insufficient.
>
> Keep exactly one application project with one handwritten C# file, two separate XAML files, and a separate NUnit project. Use the exact product name, public contracts, control names, settings schema, keyboard behavior, validation, limits and visual dimensions below. Preserve the documented quirks. Do not add features or substitute a framework. Use ordinary Windows user permissions throughout.
>
> Work through the stage table in order. After each stage, compare your files with its check. If context is limited, record the last completed stage and reread the specified sections as you continue. Fix failures at their cause. Never lower an expected count or remove an assertion to get a pass. At the end report the output paths, test totals, checks actually run, remaining differences and any environmental blockers.

### Build sequence

| Stage | Read | Deliver and check |
| --- | --- | --- |
| A | [Project](#2-project-and-environment), [contracts](#3-public-contracts) | Create the solution, two projects, app startup, empty main window and records. Restore and build. Check for a single generated WPF entry point. |
| B | [Matching](#4-matching-rules), [scanner](#5-scanning-and-preview-data) | Implement the matcher and scanner. Exercise the expression cases and the hit coordinates in section 11. |
| C | [Traversal](#6-search-execution), [settings](#7-settings-and-editor) | Implement the concurrent search and preferences. Complete all 37 non-window test cases. |
| D | [Layout](#8-window-and-visual-design), [interactions](#9-window-behavior), [dialogs](#10-menus-and-dialogs) | Finish the XAML, single C# file and dialogs. Check each named control and event. |
| E | [Tests](#11-executable-acceptance-tests) | Add the real-window test. Run all 38 cases together in Release. Inspect the rendered UI. |
| F | [Release](#12-build-and-package), [final review](#13-final-review) | Publish, include licenses and the guide, verify the ZIP and report results. |

**Target experience.** Enter `*.cs`, `exception` and a directory, then press Enter. Rows arrive during a recursive scan. When the scan ends the first row is selected unless the user already selected one. The right pane shows its C# source, with a green highlight on `Exception` inside `InvalidOperationException`. F3 advances to the next occurrence. Ctrl+Enter opens the external editor at the caret. Every search uses the current files. There is no index.

**Scope boundaries.** One window with a single search surface and modal dialogs. No tabs, editable file view, viewer-specific second search, background service, automatic exclusion list, document conversion, archive extraction, OCR, file mutation tools, shell registration, telemetry or administrator requirement. Preserve the distinction between files, occurrences and displayed highlights. The target is equivalent behavior and appearance. Build hashes, elapsed times, filesystem enumeration order, DPI and native Windows controls can vary.

## 2. Project and environment

Build on Windows x64 using a standard account, a .NET SDK that can target `net10.0-windows`, Windows desktop targeting support, the .NET 10 Desktop Runtime for framework-dependent tests, and access to NuGet packages. The reference build used SDK 11.0.101 targeting .NET 10 with desktop runtime 10.0.16. Those patch versions describe a known working setup. Keep the target framework at .NET 10.

Run the individual .NET CLI commands in section 12 directly in an approved terminal. Use File Explorer for packaging. Do not create or run build or packaging scripts.

Use a user-writable checkout, temporary directory and package cache. Check `dotnet --list-sdks`, `dotnet --list-runtimes` and `dotnet nuget list source` in the actual build shell. A missing SDK, unreachable package feed, unavailable desktop session or application control policy can block a specific step. Use an approved user-local toolchain or package cache where available. Do not require elevation, modify system policies or install services. The distributed application includes its runtime.

### Required tree

```text
TextSearchV3/
  .gitignore
  TextSearchV3.slnx
  README.md
  AvalonEdit-LICENSE.txt
  Desktop/
    TextSearchV3.csproj
    App.xaml
    MainWindow.xaml
    TextSearchV3.cs
  Tests/
    Search.Tests.csproj
    SearchTests.cs
    WindowTests.cs
```

- Use a standard XML `.slnx` solution containing just `Desktop/TextSearchV3.csproj` and `Tests/Search.Tests.csproj`. If the SDK creates an older solution format, explicitly select SLNX. Build both projects with `Microsoft.NET.Sdk`, `TargetFramework=net10.0-windows`, `Nullable=enable`, `ImplicitUsings=enable` and `UseWPF=true`.
- Desktop sets `OutputType=WinExe` and `RootNamespace=TextSearchV3`. Assembly/product name and executable stem are `TextSearchV3`. Reference NuGet **AvalonEdit 6.3.1.120**. Its CLR namespace starts with `ICSharpCode.AvalonEdit`. Use the XAML namespace `http://icsharpcode.net/sharpdevelop/avalonedit`.
- Tests set `IsTestProject=true`, namespace `TextSearchV3.Tests`, and reference `../Desktop/TextSearchV3.csproj` directly. Packages are **Microsoft.NET.Test.Sdk 17.14.0**, **NUnit 4.3.2**, **NUnit3TestAdapter 5.0.0**. Do not create a third project.
- `App.xaml` defines `TextSearchV3.App` and startup URI `MainWindow.xaml`. `MainWindow.xaml` defines `TextSearchV3.MainWindow`. Use WPF's default build actions. All handwritten application types, including both partial classes and all event handlers, live in `Desktop/TextSearchV3.cs` in namespace `TextSearchV3`. Remove template code-behind files. WPF-generated files under `obj` are expected. Do not add a hand-written Main entry point.
- The seven regions of that C# file, in order, are **Application**, **Search criteria and expressions**, **Text scanning and preview**, **Search workers and directory traversal**, **Preferences and history**, **Main window and match highlighting**, **Dialogs and menus**. The last two may both declare partial `MainWindow`. Build secondary dialogs in C#. Use direct code-behind, an observable results collection and asynchronous operations.
- The application class derives from `System.Windows.Application`. The window derives from `Window`. Import `System.IO` explicitly in WPF files. Qualify `System.IO.Path` when a member called `Path` would shadow it. Use WPF `Microsoft.Win32` dialogs. Ignore `bin/`, `obj/`, `TestResults/`, `artifacts/`, `.vs/` and `*.user` in version control.

## 3. Public contracts

Use the following identifiers and member order so the tests and persisted data agree. Use the tables as interface definitions.

### Criteria and records

`MatchMode` is an enum. Numeric values are part of the settings format.

| Value | Member | UI label | Name dropdown index | Content dropdown index |
| ---: | --- | --- | ---: | ---: |
| 0 | Wildcards | Wildcards | 0 | unavailable |
| 1 | PlainText | Plain text | 1 | 0 |
| 2 | WholeWord | Whole word | 2 | 1 |
| 3 | Regex | Regex | 3 | 2 |
| 4 | Boolean | Boolean | 4 | 3 |

`Query` is a public sealed positional record with optional parameters in this exact order. Preserve raw strings in the record for history, equality and reloading.

| Position | Property | Type | Default |
| ---: | --- | --- | --- |
| 1 | Roots | string | empty |
| 2 | Names | string | `*` |
| 3 | Content | string | empty |
| 4 | Exclusions | string | empty |
| 5 | NameMode | MatchMode | Wildcards |
| 6 | ContentMode | MatchMode | PlainText |
| 7 | NameCase | bool | false |
| 8 | ContentCase | bool | false |
| 9 | Recursive | bool | true |
| 10 | SameLine | bool | false |

| Public type | Data in constructor order | Interpretation |
| --- | --- | --- |
| `Hit`, readonly record struct | int Line, int Column, int Length | Line and column start at 1. Column and length use UTF-16 code units. |
| `Scan`, record | bool Matches, long Count, bool Binary default false, FileAvailability Availability default Local | Count can be zero for a qualifying negative query. |
| `Preview`, record | string Text, List of Hit named Hits, string Notice, FileAvailability Availability default Local | Empty string means no notice. |
| `Result`, record | string Path, nullable long Hits | Add computed string Name from the leaf filename and Folder from its parent directory. Null hits mean filename-only. |

### Callable surface

| Owner | Members and return values |
| --- | --- |
| `Expression` | Constructor takes string value, MatchMode mode, bool sensitive. Read-only int Count. Provide three static helpers. Pattern(pattern, sensitive) returns a Regex, Glob(mask) a regex fragment, and Parts(list) a string array. |
| `Expression` matching | IsMatch(text) returns bool. Check(text, bool[] flags) overwrites each flag. Accepts(flags) returns bool. Collect(text, int line, flags, nullable hit list, CancellationToken token) returns a long. Pass null for the list during scanning. |
| `TextSearch`, static | Constants HitLimit = 50,000 and PreviewBytes = 8,388,608. File(path, Expression expr, bool sameLine, ManualResetEventSlim gate, CancellationToken token) returns Scan. Load(path, nullable Expression expr, bool sameLine, CancellationToken token) returns Preview. |
| `SearchRun`, sealed and disposable | Constructor takes Query query and int workers. Expose Query, nullable Expression Content, bool SameLine, Paused and Cancelled. Read-only int Checked, Scanned, Binary, CloudSkipped, Excluded, Errors, Links, Found. Issues returns a string-array snapshot. Pause(), Resume(), Cancel(), Dispose(). |
| `SearchRun.ExecuteAsync` | Returns Task. Single argument is a callback accepting Result and CancellationToken and returning ValueTask. Multiple workers may call it concurrently. Await every call. |
| `Preferences` | Six public read/write properties in section 7. Static Load(file) returns Preferences. Save(file) and Remember(Query item) return void. EditorCommand(file, int line, int column) returns ProcessStartInfo without starting it. |
| `MainWindow` | Public default constructor and public overload taking string settingsFile. The overload must use only the supplied path for preferences. It is essential for the UI test. |
| `HitColorizer` | Internal sealed AvalonEdit DocumentColorizingTransformer. Index hits by line, track the active Hit, support resetting the collection. |

## 4. Matching rules

### Rules common to the two fields

- A null, empty or whitespace-only **filename** criterion disables name filtering. Empty **content** disables content matching. Spaces alone in Plain text content are significant. Do not trim the two expressions globally.
- Construct a separate expression per enabled field once per run. Only the current case switch applies. Match the filename against the **leaf name including extension**. Match content against lines without their delimiters. Plain text and Boolean terms are ordinal substring comparisons, with ordinal ignore-case when insensitive.
- Regex, Whole word, wildcard masks and folder exclusions use .NET Regex with CultureInvariant, plus IgnoreCase when insensitive. Give each regex a **500 ms match timeout**. Use the user's regex as supplied. Do not inject multiline, singleline or whole-string anchors into ordinary regex mode. Invalid patterns surface as RegexParseException at construction.
- Whole word treats the entire value as a single literal. Surround the regex-escaped value with `(?<!\w)` and `(?!\w)`. Underscores belong to words. Literal `a.b` must not match `aab`.
- The list splitter used for masks, roots and excluded folders splits on semicolon, CR or LF, trims entries and discards empty entries. Quotes cannot protect embedded separators. It does not apply to ordinary text or regex fields.

### Wildcards

Escape all regex metacharacters, then translate escaped `*` to `.*` and escaped `?` to `.`. Anchor every filename pattern between `\A` and `\z`. One mask starting with `!` or case-insensitive `NOT:` is an exclusion. Remove only that prefix. Every exclusion needs its own prefix. A matching exclusion wins over every inclusion. Otherwise accept any positive match, or accept all if there are no positive masks. `*` includes extensionless files. `*.*` requires a dot.

Example for `*.cs;*.xaml;!*.g.cs;!*.Designer.cs`: include `Window.xaml` and `App.cs`, reject `App.g.cs`, `View.Designer.cs` and `App.cs.bak`. For `!*.tmp;*.log` only non-excluded LOG files pass.

### Boolean syntax

Tokenize left to right. Skip whitespace outside quotes. Parentheses are individual tokens. A bare word ends at whitespace, a parenthesis or a double quote. Only the exact uppercase bare words `AND`, `OR`, `NOT` are operators, even when Match case is off. Quoted phrases are single literal terms. Inside double quotes, backslash followed by a double quote represents a literal quote. Keep other backslashes. A quoted operator is a term. Limit input to 256 tokens before the end marker.

```text
expression  = disjunction, end
disjunction = conjunction, zero or more (OR, conjunction)
conjunction = factor, zero or more (AND, factor) or adjacent factors
factor      = NOT, factor
            | opening parenthesis, disjunction, closing parenthesis
            | literal term
```

Interpret an upcoming term, opening parenthesis or NOT immediately after a factor as implicit AND. NOT binds tightest, then AND, then OR. Parse the entire input. Build an evaluator over term-presence flags rather than reparsing lines. When a loop combines expressions, capture the previous evaluator and the new operand separately to avoid a self-referencing closure.

Assign each distinct literal term one index using the chosen ordinal case comparer. Propagate a negative-polarity flag through nested groups, toggling it at each NOT. Record an index as **positive** if it appears under an even number of negations anywhere. The same term in both polarities remains positive. Repeated terms share one index. Boolean terms have no wildcard, stemming, proximity or word-boundary behavior.

**Acceptance and counting are separate.** Check every distinct term even if Boolean evaluation could short-circuit. In Whole file mode, OR each term’s presence across lines, then evaluate the expression once at EOF. Count occurrences of every positive term on every line in an accepted file. Same line evaluates each line independently and counts positive terms only on accepted lines. Same line applies only to Boolean content. In either mode a match can have zero hits. Terms in an unsatisfied branch can still be highlighted if another branch qualifies the file or line.

| Content with `\n` indicating LF | Boolean expression | Whole file | Same line |
| --- | --- | --- | --- |
| `alpha\nbeta` | `alpha AND beta` | accepted, 2 | rejected |
| `alpha beta\nalpha` | `alpha NOT beta` | rejected | accepted, 1 on line 2 |
| `alpha\nbeta` | `NOT zeta` | accepted, 0 | accepted, 0 |
| Empty file | `NOT zeta` | accepted, 0 | rejected, no lines |
| `cat dog` | `cat OR (dog AND bird)` | accepted, 2 | accepted, 2 |
| `Alpha alpha` | `alpha OR ALPHA`, insensitive | accepted, 2 | accepted, 2 |

For **filename** matching, the reference uses a shortcut when there is exactly one distinct term and it is positive. It returns that term's match directly. This also applies to unusual mixed expressions such as `cat OR NOT cat` used as a name query. Preserve this distinction from the full content evaluator.

### Validation messages

Reject invalid input before replacing a prior run. Use ArgumentException for these expression errors.

| Condition | Message |
| --- | --- |
| Direct expression construction with an empty value | Please enter a search term. |
| Nonblank wildcard list containing no patterns | Enter a filename pattern. |
| A bare exclusion prefix | Enter a pattern after the exclusion prefix. |
| More than 256 Boolean tokens | Use at most 256 Boolean tokens. |
| Empty or unterminated quoted phrase | Check the quotes in the Boolean expression. |
| Trailing unmatched close | Unexpected closing parenthesis. |
| A group lacks its closing delimiter | Missing closing parenthesis. |
| No valid factor where a term is required | Expected a word or phrase in the Boolean expression. |

## 5. Scanning and preview data

### Always protect online-only content

Cloud protection is permanent. No checkbox, preference, confirmation override or retry that opens an unknown file. Apply it to the search engine, automatic selection, manual preview and every external editor action. Filename matching uses only directory entries and still lists online-only files with blank Hits. Directory discovery can fetch names and metadata. Do not issue requests to download, pin or change the sync state of any file.

Include a public `FileAvailability` enum (Local, OnlineOnly, Link) and static `FileAccessPolicy` in the scanning region. Use Windows metadata, never assumptions about path names or extensions. The rules below describe .NET interop with the Windows SDK. They require no extra NuGet dependency.

1. `Inspect(path)` resolves the absolute path. For drive/share roots permit enumeration. Otherwise use Unicode `FindFirstFileW` on the exact path, with extended drive or UNC syntax for long paths, and release the search handle with `FindClose`. A failed lookup is an IOException. WIN32_FIND_DATAW is 592 bytes with DWORD attributes at byte 0 and reparse tag (dwReserved0) at byte 36. This checks the entry before opening its data stream.
2. `Classify(attributes, tag)` identifies a Windows cloud tag when clearing mask `0x0000F000` leaves `0x9000001A`. All 16 variants count. If ReparsePoint is present but this test fails, return Link. Never follow a junction, symbolic link or unknown reparse point for content. Ordinary and recognized cloud directories may be enumerated even when their contents are virtual. Classify their children individually.
3. For files, Offline (`0x1000`), RecallOnOpen (`0x00040000` from directory enumeration) or RecallOnDataAccess (`0x00400000`) each mean OnlineOnly. An ordinary file without these markers is Local. A pinning preference alone cannot establish availability.
4. For a cloud reparse file with none of those flags use `CfGetPlaceholderStateFromAttributeTag` in the Windows system library `CldApi.dll` with the attributes and tag. Invalid state (all bits set), missing placeholder bit (`0x01`) or unavailable API is an IOException. Partial (`0x10`) or partially on disk (`0x20`) means OnlineOnly. Otherwise the file is Local. On failure never fall back to reading the file.
5. For both File and Load, check cancellation, then call Inspect immediately before opening. Only if Local, open the stream and recheck the actual handle with `GetFileInformationByHandleEx`, FileAttributeTagInfo (class 9, two DWORDs, 8 bytes) before reading any bytes. Mask off the RecallOnOpen bit for this second query because that bit can represent extended attributes outside directory enumeration. Dispose the stream on rejection or metadata failure. This reduces the risk of state changes while files are queued. A provider can still change state independently.
6. Return a rejected Scan with zero count, Binary false and the specific blocked availability. A blocked Preview has empty text and hit list, the availability and one of these notices.
   - OnlineOnly — `Online-only or partially downloaded. Make this file available locally, then select it again.`
   - Link — `This link cannot be opened here. Select the original local file instead.`

### Streaming content scan

Open existing files read-only with FileShare.ReadWrite and FileShare.Delete combined, sequential access, FileStream buffer size 1. Use a StreamReader with UTF-8 fallback, BOM detection enabled and a 4,096-byte buffer. Support UTF-8 with or without BOM and BOM-marked UTF-16 and UTF-32. There is no extension allowlist or legacy encoding retry.

Use the same logical scanner for search and preview. The normal search keeps counts only. The preview optionally collects positions. Allocate mutable flag arrays, counters, line fragments and buffers separately for each file. The expression may be shared by workers.

```text
scan(reader, optional matcher, sameLine, optional hit list, optional pause gate, cancellation):
    initialize line number and 64-bit occurrence count to zero
    initialize line flags and file flags to false for every term
    initialize acceptedAnyLine and previousBlockEndedInCR to false
    rent a character buffer, request at most 8,192 characters per read
    for each nonempty decoded block:
        check cancellation and wait on the gate if supplied
        if any decoded character is U+0000 through U+0008 inclusive or U+FFFD:
            return a binary rejection with count zero, even after earlier matches
        if no matcher: continue checking blocks for binary data only
        if previous block ended in CR and first character is LF: consume that LF
        remember whether this block's original final character is CR
        split on CRLF, lone CR or lone LF, retaining any unfinished line
        for each terminated line, including empty lines: process it exactly once
    process any unfinished final line, without inventing a line after a trailing delimiter
    always return the rented buffer, including on error or cancellation
    accept when no matcher, otherwise use acceptedAnyLine for Same line
        or evaluate the accumulated file flags for Whole file
    return acceptance, count and binary=false

process(line):
    check cancellation and wait on the gate if supplied
    increment the line number and overwrite every line flag
    if Same line:
        if expression fails here: return from this line only
        set acceptedAnyLine
    otherwise accumulate each line flag into the corresponding file flag using OR
    for each positive term present on this line:
        enumerate all its occurrences and check cancellation on each occurrence
        count every occurrence, retaining positions only when requested and under the cap
```

- Limit one physical line to **16,777,216 decoded characters**, including any fragment accumulated from earlier blocks. Check before appending each segment. Exceeding it throws IOException with `A text line exceeded the 16 million character limit.` Record the error and skip that file. A line exactly at the limit is allowed.
- Search literals by successive index lookups advancing by the matched term length. For regex terms enumerate .NET matches, including zero-length matches, using the engine’s advancement rules. Each positive term counts independently. `aa` in `aaaa` counts twice. Different terms may overlap. Never stop after the first match or after the navigation limit.
- Supply Hit(line number, match offset plus one, length) for every recorded occurrence. For a tab, count one character in the column calculation. A decoded U+FFFD triggers binary rejection even when it is an intentional replacement character. A filename-only search never opens the file during discovery.

### Preview outcomes

Recheck availability on every selection using the policy above. Only for a local file, use the run's original expression and scope with the current data. Apply these rules in order.

| Condition | Text, hit list and notice |
| --- | --- |
| Stream length greater than 8,388,608 bytes | Empty text and hits. `Over 8 MB. Open in your external editor to view this file.` |
| At or below that size | Read the entire string using UTF-8 with BOM detection and a 16,384-byte reader buffer. Check cancellation after reading. Run the shared scanner over the string, without the search pause gate. |
| Binary detection | Empty text and hits. `Binary or unsupported encoding. No text preview.` |
| No longer qualifies | Show current text, clear hits and display `This file no longer matches the search.` |
| More than 50,000 occurrences | Retain the first 50,000 positions collected, then sort by line and column. Display `Navigation limited to 50,000 hits.` with culture-aware integer formatting. |
| Other success | Show current text and positions sorted by line then column. No notice. Filename-only previews still perform the binary check. |

The 8 MiB limit only applies to preview. The 50,000 limit applies to stored positions and the navigation denominator. The result row always shows the full search-time count, even after a preview changes.

## 6. Search execution

### Validate the entire run synchronously

1. Require 1 through 64 search workers, otherwise show `Choose between 1 and 64 workers.` Workers limit concurrent file searches. Windows schedules them. There is no affinity mask or CPU percentage setting.
2. Split Roots using the list splitter. For each entry trim surrounding double quotes, expand environment variables, resolve a full Windows path and trim its ending directory separator while preserving drive roots. Deduplicate with ordinal ignore-case, keeping the first occurrence. Keep the original query for display.
3. No roots gives `Choose a folder to search.` Accept existing directories and explicit files. If any root is unavailable, reject the entire new run with `Cannot access this location: {root}`. Perform this check before compiling the matchers.
4. Compile the enabled name and content expressions and the folder masks. Effective SameLine is true only when the query requests it and ContentMode is Boolean.
5. For each exclusion entry normalize forward slashes to backslashes, remove trailing backslashes, convert glob characters as for filenames and match case-insensitively against the directory's full path. Require the start of the path or a literal backslash immediately before the mask and end of string immediately after it. The regex prefix is `(?:\A|\\)` and suffix is `\z`. Wildcards can span separators. `obj` matches a final folder named obj and leaves `objects` alone. `src\generated` matches that suffix at any depth. No exclusions are enabled initially.

### Queues, workers and cancellation

```text
one traversal task
    -> bounded channel of 512 candidate paths, single writer, wait when full
    -> N worker tasks (default 2)
    -> awaited emit(result, run token)
    -> bounded channel of 2,048 results, single reader, wait when full
    -> UI dispatcher timer every 60 ms, at most 500 rows per flush
    -> observable collection and virtualized DataGrid
```

**Producer.** Run on the thread pool. Initialize a LIFO stack from the reversed root list and an ordinal-ignore-case visited set. Pop a path, wait on the initially open pause gate with the cancellation token, skip repeats and mark it visited. For an explicit file run the name check immediately. If a path disappeared after validation, record `Folder unavailable.` For a directory, check its Windows reparse tag before enumeration, including explicitly entered directories. Count a Link and skip it. For ordinary or recognized cloud folders, test exclusions. Count an excluded directory once and prune its descendants.

Enumerate immediate files and directories with DirectoryInfo.EnumerateFileSystemInfos. Check the gate between entries. Consider all files, including hidden and system files. For directories, recurse only if enabled. If recursing, push each directory. Apply the directory policy when popping it. Explicit files still use the same protected content and preview paths. An excluded parent prunes that traversal, but an explicitly supplied descendant is evaluated as its own root. The visited set tracks popped paths. It prevents repeated directory walks, but an explicitly supplied file also found under a supplied directory can appear twice. Preserve this edge case.

For a file increment Checked, test the leaf name if a name matcher exists, then await a token-aware write if accepted. Always complete the path writer in a finally step. Do not require a fully enumerated tree before searching content.

**Workers.** Start exactly N thread-pool consumers and one producer. Each consumer asynchronously reads paths with the run token, waits on the gate, performs the optional guarded scan, counts OnlineOnly and Link skips separately before incrementing Scanned, skips rejected scans, waits on the gate again, and awaits the output callback. A filename-only result has null Hits. A qualifying content result has a 64-bit count, possibly zero. Increment Found only after emission succeeds. Row arrival order can differ between runs.

**State and failures.** One cancellation source and an initially signaled ManualResetEventSlim per run. Pause resets the gate. Resume sets it. Cancel cancels the token, including waits while paused, reads, writes and blocked output callbacks. Do not block the dispatcher awaiting a worker. Ignore OperationCanceledException only for cancellation of this run. On an unexpected failure cancel siblings and propagate the failure. Await all tasks before disposing run resources. Keep completed run metadata available for Details and previews until replaced or closed.

| Counter | Exact increment point |
| --- | --- |
| Checked | Each file considered, before the name filter. |
| Scanned, rendered as read | Each content scan that read a local stream, including binary or nonmatching files. Excludes failed reads, blocked files and filename-only results. |
| Binary | Returned scan marked binary. |
| Excluded | Encountered directory pruned by a mask. |
| CloudSkipped | Filename candidates skipped for OnlineOnly availability during a content scan. Exclude previews, editor attempts, filename-only matches, filtered names and errors. |
| Links | Non-cloud directory reparse points skipped during traversal and file links blocked during content search. |
| Errors | Each recoverable exception. Store the first 100 details only. |
| Found | Each result successfully emitted. The UI shows the separate count of rows already added. |

Use interlocked increments and volatile reads or equivalent. Store issue strings in a concurrent queue as `path — exception message`. Handle IOException, UnauthorizedAccessException, RegexMatchTimeoutException and System.Security.SecurityException at the affected entry, directory or file. Continue elsewhere. A directory enumeration failure can terminate that directory's enumeration. Never report a cancellation as a file error.

**Diagnostic fixture.** Under one temporary root create `a.cs` containing `exception exception`, `b.cs` containing `other`, `c.txt` containing `exception`, `bad.cs` containing a NUL, and `obj\skip.cs` containing `exception`. Use `*.cs`, Plain text `exception`, recursive on and `obj` excluded. Expect Checked 4, Scanned 3, Binary 1, Excluded 1, Links 0, Errors 0, Found 1 and a single row `a.cs` with 2 hits. Clear content and rerun. Expect Checked 4, Scanned 0, Binary 0, Excluded 1 and 3 rows with blank Hits.

## 7. Settings and editor

### JSON compatibility

Use `%LOCALAPPDATA%\TextSearchV3\settings.json` for the normal constructor. No writes to the application folder. Serialize the following PascalCase properties with System.Text.Json, indented, numeric enums, no custom converters. This synthetic example shows one saved search and a different favorite. Use the fresh defaults below on first launch.

```json
{
  "Workers": 2,
  "Editor": "C:\\Program Files\\Microsoft VS Code\\Code.exe",
  "Arguments": "--goto \"{file}:{line}:{column}\"",
  "History": [
    {
      "Roots": "C:\\Example",
      "Names": "*.cs",
      "Content": "exception",
      "Exclusions": "obj;bin",
      "NameMode": 0,
      "ContentMode": 1,
      "NameCase": false,
      "ContentCase": false,
      "Recursive": true,
      "SameLine": false
    }
  ],
  "Favorites": {
    "C# errors": {
      "Roots": "C:\\Example",
      "Names": "*.cs;!*.g.cs",
      "Content": "throw AND exception",
      "Exclusions": "obj;bin",
      "NameMode": 0,
      "ContentMode": 4,
      "NameCase": false,
      "ContentCase": false,
      "Recursive": true,
      "SameLine": true
    }
  },
  "Filters": {
    "Build folders": "obj;bin"
  }
}
```

- Defaults are 2 workers, editor discovery below, the VS Code argument template, an empty List of Query for History, an empty SortedDictionary from string to Query for Favorites and an empty SortedDictionary from string to string for Filters. Use the ordinary sorted dictionary comparer. No canned data, saved results or cached content.
- Missing file gives defaults. Invalid JSON propagates from the loader. Reject null deserialized preferences, worker count outside 1–64 or null Editor, Arguments, History, Favorites or Filters with InvalidDataException, `Invalid settings.` At startup catch load errors, use defaults and set the status to `Settings could not be loaded. ` followed by the exception message. Do not erase the bad file just by opening the window.
- Remember a query immediately after valid construction, even if subsequently cancelled. Remove every equal record, insert it first and retain the newest 20 distinct queries. Equality includes all ten raw fields. No date or time is part of the record. Restore only the newest criteria on startup. Do not auto-run.
- On each save create the parent if needed, write a UTF-8 file alongside the target whose name is the full target name plus a dot, a fresh 32-hex-digit GUID and `.tmp`. Replace the destination by moving the temporary file with overwrite. In finally remove only a leftover temporary file from this save. Display `Could not save settings. ` plus the error on failure. Preserve in-memory choices and allow the search to continue.

### External editor and file operations

Look for `Code.exe` under the Windows special folders. Check LocalApplicationData plus `Programs\Microsoft VS Code` first, then ProgramFiles plus `Microsoft VS Code`, then ProgramFilesX86 plus `Microsoft VS Code`. Use the first existing executable or an empty path. Default arguments are `--goto "{file}:{line}:{column}"`.

On editor launch require a selected row. Check that the selected file still exists, otherwise alert `File is no longer available.` Recheck availability even when a local preview is cached. If blocked, show its notice, disable OpenEditor and return without launching any process. Apply to the button, context menu, double-click and Ctrl+Enter. If the configured executable is missing open Settings, stop on Cancel, and repeat the availability check after saving. Use the **current viewer caret**, including a manual reposition, with one-based line and column. Validate the executable and `{file}` placeholder. EditorCommand errors are `Choose an editor executable in Settings.` and `Editor arguments must include {file}.` Replace literal placeholders in order `{line}`, `{column}`, then `{file}`. Keep quoting controlled by the argument template. Use ProcessStartInfo with the executable separate from arguments and UseShellExecute false. Do not pass the command through a shell. Start the editor without waiting and dispose of the process handle.

**Copy path** and **Copy full path** copy the selected full path as text. **Show in Explorer** starts `explorer.exe` with `/select,"{full path}"`. With no selected row these actions do nothing. Show failures in an owner-bound information message box titled `TextSearchV3` with OK.

## 8. Window and visual design

Use standard resizable Windows chrome and native WPF controls. Measurements are device-independent units. Four numbers mean left, top, right, bottom. Two numbers mean horizontal, vertical. The sketch shows positions after searching. Use section 9 for the initial empty state. The dimensions below govern sizing.

```text
┌──────────────────────────────────────────────────────────────────────────────────────────┐
│ [⌕] TextSearchV3                              History    Favorites    Settings    Help   │
├──────────────────────────────────────────────────────────────────────────────────────────┤
│ File name        [ *.cs                   ] [ Wildcards ▾ ] □ Match case      [ Search ] │
│ Containing text  [ exception              ] [ Plain text▾ ] □ Match case      [ Pause  ] │
│ Look in          [ C:\Example             ] [Browse folders…] ☑ Include subfolders [Stop] │
│ Exclude folders  [                        ] [Saved filters ▾] Reset criteria   2 workers │
├────────────────────────────────────────┬─┬───────────────────────────────────────────────┤
│ Results   1                 Copy path  │ │ MessageWindow.cs   1 / 2  ↑ ↓ Open in editor ↗│
├───────────────┬────────────────┬───────┤ │  1 using System;                              │
│ Name          │ Location       │ Hits  │ │  2                                            │
│ MessageWindow…│ C:\Example     │ 2     │ │  3 public class MessageWindow                 │
│                                        │ │  …                                            │
│                                        │ │  7     throw new InvalidOperationException(); │
│                                        │ │  …                                            │
├────────────────────────────────────────┴─┴───────────────────────────────────────────────┤
│ ● Completed   •   2 checked   •   1 read   •   …   •   0 errors          0.12 s  Details │
└──────────────────────────────────────────────────────────────────────────────────────────┘
```

### Global style and geometry

- Title `TextSearchV3`. Width 1320, height 830, minimum 1020 × 570, centered on screen. Clamp requested starting dimensions individually to SystemParameters.WorkArea. Enable layout rounding. White window and root DockPanel. Segoe UI 13, text `#1C3049`. Define application brushes Line `#D7DFE8`, Dim `#506279`, Accent `#1261C8`.
- Default button template is a one-unit border with corner radius 5 around centered content recognizing access keys. White background, text `#24374F`, Line border, padding 12,5, minimum height 30, hand cursor. Hover sets border `#5992D6` and surface opacity 0.82. Keyboard focus border `#0867DE`. Pressed opacity 0.65, disabled 0.48. `Primary` derives from the default with Accent fill and border, white semibold text. `Flat` derives from default with transparent background and border and padding 9,4.
- TextBoxes use padding 7,3, border `#BBC9D9`, minimum height 29. ComboBoxes use padding 7,4 and minimum height 29. Center content vertically. Center CheckBoxes and their content vertically. Field labels are semibold and vertically centered. Icon font is Segoe MDL2 Assets, size 14 with right margin 7 unless overridden.
- Dock the toolbar top, criteria top, status bottom, then let the two-pane workspace fill the remainder. Toolbar and status backgrounds `#F3F7FC`. One-unit Line separators.

### Toolbar and criteria

Toolbar padding 17,8. On the left draw a 30 × 30 Accent tile with corner radius 7 and white magnifier. Use stroke width 2, circular lens radius 6 centered at (11,11), handle from (15,15) to (20,20) with rounded end and top-left inset 2. Leave 10 units then render adjacent semibold size-17 runs `TextSearch` in body color and `V3` in Accent with no intervening space. Right-aligned horizontal flat buttons in order History (U+E81C), Favorites (U+E734), Settings (U+E713), Help (text only). Help tooltip `Search syntax and shortcuts (F1)`.

Criteria border padding 18,10,18,11. Outer grid has flexible left column and 145-unit action column. Name the left grid `Criteria`. Four 36-unit rows, five columns of widths 115, remaining width, 146, 118, 121. All fields are single-line. Center vertically. The identifiers below are WPF names and must match exactly.

| Row label | Flexible edit box | Column 3 | Column 4 | Column 5 |
| --- | --- | --- | --- | --- |
| File name | `Names` | `NameMode` ComboBox | `NameCase` Match case | empty |
| Containing text | `ContentTerm` | `ContentMode` ComboBox | `ContentCase` Match case | `Scope` ComboBox |
| Look in | `Roots` | Browse folders… | `Recursive` Include subfolders, span two | continued |
| Exclude folders | `Exclusions` | Saved filters ▾ | Reset criteria, span two | continued |

Column 3 has left margin 8. Checkboxes have left margin 11. Reset criteria is a left-aligned flat Accent button with left margin 4. Use the mode labels and indices from section 3. Scope items are `Whole file` then `Same line`. Collapse the entire control except when ContentMode index is 3. Guard against initialization events before Scope exists. Preserve the hidden scope selection when modes change. Apply and read all ten fields, adding 1 to the content index on read and subtracting 1 on load.

Field tooltips in row order are `Example: *.cs;*.xaml;!*.g.cs`, `Leave blank for a filename-only search`, `Separate folders with semicolons` and `Folder names or paths, separated by semicolons. Example: .git;bin;obj;build*`. Scope tooltip is `Boolean scope`.

In the right column, stack controls vertically with outer margin 16,3,0,0. First `Start` is a Primary button labeled Search, magnifier U+E721, height 35, tooltip `Start search (Enter or F5)`. Then `Pause`, `Stop` and `WorkerInfo` each separated by 6 units. Stop tooltip `Cancel search (Esc)`. WorkerInfo is centered, size 12 Dim with singular `1 worker` or plural `2 workers` etc.

### Workspace and status

Use column widths 46-star, 5, 54-star with minimum pane widths 320 and 460. The central GridSplitter fills its column, color `#DFE6EF`, drag preview enabled. Both pane headers are 45 high with `#F7F9FC` backgrounds and bottom Line border. Titles are size 14 semibold.

**Left pane.** Header padding 13,6, `ResultsTitle` on the left initially Results, flat `Copy` button labeled Copy path at the right. Below place `Results` DataGrid and overlay `EmptyResults` in the same grid.

| Column header | Binding | Width and cell behavior |
| --- | --- | --- |
| Name | Name | 2-star, minimum 90, character ellipsis, full Path tooltip |
| Location | Folder | 3-star, minimum 95, character ellipsis, full Path tooltip |
| Hits | Hits | 68, integer format N0, null is blank |

Use read-only, single full-row selection, column headers only, manual columns, row virtualization, no add-row, no grid lines or outer border. Allow normal WPF column sorting. White background with alternating `#F7F9FC`, row height 29. Header cells white, Dim semibold, padding 10,6, one-unit bottom and right borders. Body cells vertically centered with padding 10,0, no border, foreground `#23384F`. Selected cells `#D8EAFF` with foreground `#074698`. Context menu order is Open in external editor, Show in Explorer, Copy full path.

Center the non-interactive empty overlay. Stack magnifier U+E721 size 28 in `#6587B0`, `EmptyTitle` size 17 semibold with margin 0,12,0,5, then `EmptyHint` in Dim. Initial copy is `Search your files` and `Choose a folder and press Enter to begin.`

**Right pane.** Header padding 12,6,9,6. Left-to-right order is `FileTitle` initially Preview with character ellipsis, `HitInfo` Dim with margin 6,0,10,0, `Prev` labeled ↑, `Next` labeled ↓, `OpenEditor` labeled Open in editor ↗. Dock the last four to the right. Arrows use font size 15, padding 9,1, separation 4. Editor button left margin 9. Tooltips are `Previous match (Shift+F3)`, `Next match (F3)` and `Open at the current line (Ctrl+Enter)`. Below the header dock a collapsed notice `Notice` at the bottom, wrapping, background `#FFF5D6` and padding 10,6.

Fill the middle with an AvalonEdit TextEditor named `Viewer`, read-only, line numbers visible, Consolas 14, padding 6,8, auto horizontal and vertical scrollbars, no word wrap. Disable clickable web and email links. A vertically centered, noninteractive white overlay `EmptyViewer` shows centered U+E943 size 30 in `#6587B0` and `PreviewHint` in Dim with top margin 12, initially `Select a file to preview its contents.`

**Footer.** Top Line border, padding 14,3. From left to right show an 8 × 8 `StatusLight` ellipse initially `#8194A9` with margin 2,0,9,0, `Status` initially Ready with character ellipsis, right-aligned Dim `Elapsed` with horizontal margin 12 and a flat Accent `Details` button. Initially the time and hit count are blank. Pause, Stop, Details, Copy, Prev, Next and OpenEditor are disabled.

## 9. Window behavior

### Initialization and input

Load preferences using the specified file, set the two item lists, apply the most recent query or defaults, bind Results to one ObservableCollection of Result, attach one HitColorizer to the viewer’s TextView line transformers, wire a DispatcherTimer and display the worker count. On Loaded focus Roots if its string is empty, otherwise ContentTerm. Settings changes affect the next search.

Handle shortcuts at window PreviewKeyDown. Mark handled only when recognized. In priority order:

| Input | Action |
| --- | --- |
| F3, with Shift for reverse | Next or previous occurrence. No hits is harmless. |
| Esc during active run | Stop, even while paused. |
| Ctrl+Enter with exactly Control | Open editor at current caret. |
| F1 | Search help. |
| F5 or Enter when a criteria TextBox is focused | F5 starts from anywhere. Enter starts from a criteria text field only. Ignore a second start during a run. |

Browse folders opens a multiselect OpenFolderDialog titled `Choose one or more search folders`. Initialize to the first split root if it is an existing directory. On OK replace Roots with the selection joined by semicolon and space. Reset criteria applies a new default Query. It leaves history, current results, preview and the captured run untouched. Loading a history item or favorite changes criteria only. Editing fields after a run must never change which expression the old results use for previews.

### Search lifecycle

| Event | Exact effects |
| --- | --- |
| Search requested | Read criteria and construct a candidate SearchRun. Show the error and return without disturbing existing results on failure. Only after success dispose the old run, install the candidate, remember it and save preferences. |
| Start | Clear rows and selection. Show EmptyResults with `Searching…` and `Results appear as files are found.` State Searching. Disable Criteria and Start, enable Pause, Stop and Details, reset Pause label and use DodgerBlue status. Start a new stopwatch and result channel, start the timer, flush once and await execution. |
| Timer tick | On the UI thread, try to dequeue up to 500 items per tick without blocking. Add them to the observable collection, collapse EmptyResults once nonempty, update the counter, status, tooltip and elapsed time. Users may select results during search. |
| Pause | Reset the gate. State Paused, button Resume. Flush immediately. Keep timer and clock running. Already queued results can appear. |
| Resume | Signal the gate. State Searching, button Pause. Flush. |
| Stop | Disable Pause and Stop, set Stopping, cancel and flush. Keep completed rows. No thread abort. |
| Tasks done | Drain all pending rows in batches, yielding at dispatcher Background priority between batches. Use Stopped if cancelled, otherwise Completed. Unexpected exceptions set Failed and alert unless closing. |
| Finalize | Stop timer and clock. Re-enable Criteria and Start. Disable Pause and Stop, restore Pause label, keep Details enabled. SeaGreen status for clean completion, DarkOrange for errors or any other terminal state. Flush. If rows exist and there is no selection, select index 0. |
| Close | Set closing flag, stop timer, cancel preview. Cancel an active run and dispose after its tasks settle. Dispose an idle run immediately. Avoid late window updates. |

On completion with no rows show `No matching files` for Completed, otherwise show the terminal state. The hint is `Check your criteria or search another folder.` or, when there were errors or cloud skips, `Some items were unavailable. See Details.`

After a flush, title is `Results   {row count}`. Use N0 for all counters and N2 then ` s` for stopwatch total seconds. Status doubles as its own full tooltip. Use three spaces around each bullet. Example for the diagnostic fixture:

```text
Completed   •   4 checked   •   3 read   •   0 cloud skipped   •   1 binary / unsupported   •   1 excluded folders   •   0 links skipped   •   0 errors
```

### Selection, navigation and highlighting

1. On selection change cancel the previous preview using its own cancellation source. Enable Copy if a row exists. Disable OpenEditor until local availability is confirmed. Disable both arrows, clear the notice and HitInfo, reset active index to −1, clear hits, coloring, syntax definition and text. Show filename and full path tooltip, or Preview with no row. Show the overlay with `Loading…` or the original selection hint.
2. If there is a row, capture its path, the run's matcher and effective SameLine. Run section 5 preview loading on a background task. Check the specific request's token before applying the result. An old request cannot overwrite newer text or clear a newer request's cancellation source. Ignore cancellation. On other current-request errors show `Preview unavailable` and the exception message in Notice.
3. On success collapse EmptyViewer and show Notice only if nonempty. If availability is OnlineOnly or Link, stop with the viewer empty and navigation and editor disabled. For Local enable OpenEditor and install the hit lookup. Use AvalonEdit HighlightingManager's extension lookup with the lowercased extension including its dot. Unknown extensions use plain text. Assign text, scroll home and, when hits exist, enable the two arrows and call Next once. Otherwise leave HitInfo blank for a filename-only run or display `0 hits` for a content query.
4. For modular navigation the new index equals (old index + direction + count) modulo count. Direction is +1 or −1. Set Active, set the caret offset via the document’s one-based line and column conversion, redraw the text view and scroll to that position. Display `1 / 2` etc. with N0 formatting. A manual caret move changes editor launch position but does not reset the current hit index.
5. For each visible document line, shade the active hit’s full nonempty line LemonChiffon. Paint hit ranges from line offset plus column minus one, excluding the end offset. Use black foreground and Aquamarine on the active hit, Gold on the rest. Ignore zero-length and out-of-bounds spans for painting. Zero-width hits still participate in navigation. Preserve syntax coloring outside hit ranges.
6. Route double-clicks only from actual DataGrid rows to the editor action. A header double-click must not launch the editor. Use section 7 for file actions.

## 10. Menus and dialogs

Build history, favorites and filter menus on demand, placed below the invoking button. Render dynamic labels in a TextBlock with maximum width 620, character ellipsis and full tooltip. Preserve literal underscores. Retain all menu items in dictionary order or history order as appropriate.

- **History** lists newest first using `{Names}   {Content}   —   {Roots}`. Applying a query is disabled while searching. Show a separator if nonempty, then Clear history enabled only when nonempty. Clear the list and save immediately. Current fields and results stay as they are.
- **Favorites** starts with `Save current favorite…`, saving all ten criteria. **Saved filters** starts with `Save current filter…`, saving only the raw Exclusions field. Disable these save actions while active and disable saving a blank filter. A favorite can be saved without search validation. If entries exist, follow with a separator, individual apply items, a separator and a `Remove…` submenu with one action per key. Applying a filter replaces the exclusion field. Show the stored value as tooltip. Removal saves immediately. Do not disable the entire toolbar during a run.
- **Save favorite / Save filter** uses an owned 400-wide dialog, Name label and initially focused 80-character input. Trim the key. Reject blank with `Enter a name.` If the key exists, show Yes/No prompt `Replace “{key}”?` titled Confirm. No leaves the dialog open. Yes replaces the entry and saves.

**Dialog style.** White, owner centered, no taskbar entry, fixed width, size height to content, no resizing, main foreground, font size 13. Stack content with margin 20,12,20,18. Semibold wrapping labels have margin 0,9,0,6. Right-align the button row with top margin 16. Cancel is the cancel action. Save is Primary, default, minimum width 80, left margin 8. Keep the dialog open on validation errors with a message titled like the dialog.

**Settings** is 570 wide. Present these fields and validation in order.

| Field | UI and validation |
| --- | --- |
| Concurrent file-search workers (1–64) | Left-aligned 68-wide input, at most 2 characters. Helper text `Applies to the next search. Windows schedules the workers.` Require integer 1–64 or show `Enter a worker count from 1 to 64.` |
| External editor executable | Path input and Browse… with an EXE file picker. Trim whitespace then enclosing double quotes. Allow empty. Otherwise require an existing file ending in .exe case-insensitively, or show `Select a valid editor .exe file.` |
| Arguments | Single-line input. Must contain literal `{file}`, otherwise `Include {file} in the arguments.` Keep the original template unchanged. |

Show these three example templates below the arguments, using Dim text at line height 20. On successful Save update workers, executable, arguments and WorkerInfo and persist. Cancelling discards changes.

```text
VS Code     --goto "{file}:{line}:{column}"
Notepad++     -n{line} -c{column} "{file}"
Other editors     "{file}"
```

**Search details** and **Search help** use 680-wide information dialogs. Show a wrapping, selectable, read-only borderless TextBox with automatic vertical scroll, maximum height the smaller of 550 and 65% of work area height. Right-align a Close cancel button at least 84 wide.

Details takes a snapshot of Status followed by Look in, File name with NameMode enum in parentheses, Containing text with ContentMode enum in parentheses and Exclude folders from the captured run. Then show `Cloud files skipped during content search: {CloudSkipped}` using N0 formatting. Follow with `Online-only files can match by name. Content search, preview and editor launch require local data. Listing synced folders can retrieve names and metadata. Junctions and symbolic links are skipped. Binary or unsupported content is skipped only when searching text.` Finish with `Errors (first 100)` and one detail per line, or `None`. The counter can exceed 100.

Use the following visible help copy, retaining line breaks between groups.

```text
FILE NAME
*.cs;*.xaml;!*.g.cs    Include C# and XAML files except generated C#.
Wildcards match the full name. * matches any sequence and ? matches one character. Prefix an exclusion with ! or NOT: in each mask.

CONTAINING TEXT
Leave blank for filename-only searches. Plain text matches substrings, Whole word uses word boundaries, and .NET regex runs on each line.
Boolean example    ("invalid operation" OR exception) AND NOT debug
Operators are uppercase. Adjacent terms imply AND. Whole file permits terms on different lines. Same line requires the complete expression on a line. Negative-only matches may have zero hits.

LOCATIONS AND EXCLUSIONS
Separate search roots and excluded folder patterns with semicolons.
.git;bin;obj;build*    Skip matching folders at any level, case-insensitively.
Saved filters store the exclusion field. Favorites store all criteria.

CLOUD FILES
Online-only files can match by name. Content search, preview and Open in editor require a local copy.
The cloud skipped count covers content searches only. Listing synced folders can retrieve metadata.

KEYBOARD
Enter or F5    Search                 Esc    Stop
F3 / Shift+F3    Next / previous hit
Ctrl+Enter    Open in editor at the caret
Double-click a result to open it. Right-click for file actions.
```

## 11. Executable acceptance tests

Recreate the baseline as **38 NUnit cases in 21 test methods**. The four parameterized methods yield 21 cases. Sixteen other SearchTests methods and one WindowTests method yield 17 more. Extra tests are welcome if reported separately. All fixture files are synthetic. Do not rely on a real repository, installed editor, user settings, clipboard contents or screen coordinates.

Use `SearchTests.cs` for the first 37 cases. Each case creates a fresh temporary directory with prefix `TextSearchV3Tests-`. Write UTF-8 without BOM unless specified, creating parents. Release handles and delete only the fixture's own temporary folder in teardown. The shared search helper uses two workers, a thread-safe result bag, awaits completion, asserts zero errors unless explicitly testing one, and sorts by Name for comparison. The UI itself does not presort.

In this section `\n`, `\r` and `\0` in **file contents** mean actual LF, CR and NUL. In regex patterns preserve backslashes. Hit triples use (line, column, length).

### Parameterized cases

Use one NUnit TestCase per table row. Call Expression.IsMatch with case sensitivity off. InvalidBoolean constructs a Boolean expression and expects ArgumentException.

| Method | Expression | Candidate | Expected |
| --- | --- | --- | --- |
| Masks | `!*.txt` | `code.cs` | true |
| Masks | `NOT:*.txt;!*.cs` | `code.cs` | false |
| Masks | `?.cs` | `a.cs` | true |
| Masks | `*.cs` | `a.cs.bak` | false |
| WordBoundary | `fish` | `selfish` | false |
| WordBoundary | `fish` | `a fish!` | true |
| WordBoundary | `a.b` | `a.b` | true |
| WordBoundary | `a.b` | `aab` | false |
| BooleanParsing | `cat OR dog AND bird` | `cat` | true |
| BooleanParsing | `cat OR dog AND bird` | `dog` | false |
| BooleanParsing | `cat NOT dog` | `cat` | true |
| BooleanParsing | `(cat OR dog) AND NOT bird` | `dog bird` | false |
| BooleanParsing | `NOT NOT cat` | `cat` | true |
| BooleanParsing | `"red fox" dog` | `dog RED FOX` | true |
| BooleanParsing | `"AND"` | `AND` | true |
| InvalidBoolean | `dog OR` | — | throws |
| InvalidBoolean | `(cat` | — | throws |
| InvalidBoolean | `cat)` | — | throws |
| InvalidBoolean | `AND cat` | — | throws |
| InvalidBoolean | `"cat` | — | throws |
| InvalidBoolean | `()` | — | throws |

### Search scenarios

**ScreenshotWorkflow.** Create these four files, then search the fixture root with `*.cs` and `exception`.

| Relative path | Exact content |
| --- | --- |
| `Main.cs` | `throw new InvalidOperationException();\r\n// Exception and exception\n` |
| `sub\Test.cs` | `exception` |
| `Other.txt` | `exception` |
| `Old.cs.bak` | `exception` |

Expect precisely Main.cs with 3 hits and sub\Test.cs with 1. Build expected absolute paths by combining each segment separately on Windows. Independently change one setting at a time from the original query. Whole word content totals 3, case-sensitive plain text totals 2, recursion off yields 1 file. Preview Main.cs with the original plain-text expression. Expect exactly (1,27,9), (2,4,9), (2,18,9).

**RootsNamesAndSubtrees.** Put `x` in each of `a\abc.cs`, `a\foo.g.cs`, `a\obj\src\foo.cs`, `b\hello.xml`, `b\binary\X.xml`, `b\special\A.CS`. Search absolute roots for a, b and a\obj, joined with semicolons. Use `*.cs;*.xml;!*.g.cs`, no content, and `obj;bin*;b\special` exclusions. Expect abc.cs and hello.xml only. With roots changed to the fixture root and its a child and exclusions cleared, expect 5. With original roots, no exclusions and name case enabled, expect 4.

**FileVsLineAndNegativeHits.** One.cs contains `alpha\nbeta\n` and Two.cs contains `alpha beta\nzeta`. Use Boolean content `alpha AND beta`. Whole file returns both. Same line returns only Two.cs. Whole-file `NOT zeta` returns One.cs with zero hits. `alpha OR alpha` totals two hits. Preview Two.cs with `alpha NOT beta` in Same line mode and expect no hits.

**FilenameOnlyIncludesBinary.** Create bad.cs containing `text\0binary`, empty extensionless file `empty` and good.cs containing `text`. No content yields all 3. Content `text` yields only good.cs. Filename Boolean `good AND cs` returns one.

**EncodingsAndRegex.** Create four files named by decimal encoding code page plus `.txt` using BOM-emitting UTF-8, UTF-16LE, UTF-16BE and UTF-32LE. Each contains `A\rB\nC\r\ncafé 123`. Use filename regex `^\d+\.txt$` and content regex `café\s+\d+`. Expect 4 results and exactly one preview hit on line 4 in each. Constructing regex `[` throws RegexParseException.

**PauseResumeAndCancel.** Create ten numbered text files containing `hit`. Use one worker and content `hit`. Pause before executing. The callback pauses immediately, increments a thread-safe count and signals a completion source with asynchronous continuations. After 70 ms paused expect zero callbacks. Resume and wait up to 5 seconds for the first callback. Cancel while paused and await completion within 5 seconds. Total callbacks must be 1.

**LimitsWorkersAndHandlesBackpressure.** Create 540 numbered text files containing `x`. Search content `x` with two workers. In the callback increment a shared in-flight counter under a lock, update the peak, yield asynchronously and decrement under the lock. Require completion within 15 seconds, peak between 1 and 2 inclusive, Found 540. This crosses the path queue capacity.

**LineBoundariesAndLongLinesMatchThePreview.** Build lines.cs from 8,191 lowercase a characters, then `\r\nhere\n`, then 24,576 lowercase a characters, then `here\rhere`. Search `here`. Require a count of 3 and preview triples (2,1,4), (3,24577,4), (4,1,4). This puts CR at the end of the first decoded block.

**CountAllMatchesWhenNavigationIsLimited.** Write 50,003 lowercase a characters to many.txt. Search `a`. The row reports 50,003 hits. Preview has 50,000 positions and a nonempty notice.

**LockedFileIsReportedAndSearchContinues.** Both locked.txt and available.txt contain `target`. Hold locked.txt open with read/write access and FileShare.None during a two-worker content search for `target`. Require Errors 1, one issue containing `locked.txt` and Found 1.

**LargeFileSearchedWithoutFullPreview.** Write 8,388,608 ASCII lowercase a characters followed by `\nmarker` to large.txt. Searching `marker` yields one hit. Preview even with no matcher returns a notice containing `8 MB`.

**CallerCanAbortWhenOutputIsBlocked.** Create one.cs containing `content`. Run a two-worker filename-only search. In the callback signal entry and await an infinite delay using the supplied token. Wait up to 5 seconds for entry, cancel and require execution to finish within 5 seconds with Cancelled true.

**PerUserPreferencesRoundTrip.** Use a nonexistent `sub\prefs.json` beneath the fixture. Default workers must be 2. Remember 23 queries with the same root and Names equal to strings 0 through 22. Remember 8 again. Save filter `code` with value `.git;obj` and favorite `source` with the same root, `*.cs`, `hello` and `.git;obj`. Set Workers to 4 and save. Reload and require 20 history entries, newest Names = 8, equal filters and favorites, and Workers 4. Temporarily set the editor to the test process executable, build the command without launching it for `C:\work dir\{line}.cs` at line 9 column 17, and assert the exact argument string `--goto "C:\work dir\{line}.cs:9:17"`. Clear history, save, reload and require empty history.

**WindowsCloudMetadata.** Test the actual Windows classifier with synthetic attributes. Offline and each recall flag block ordinary and cloud files. All 16 cloud tag variants permit directory listing even with RecallOnDataAccess. A cloud file with tag `0x9000201A` and Unpinned is local in this fixture. The base tag `0x9000001A` alone reports partial. Pinned plus Offline is blocked. Verify Link for file and directory reparse points with tags `0xA0000003`, `0xA000000C`, `0x9000001C` and zero.

**OfflineNamesRemainSearchableWithoutOpeningFiles.** Write local.cs, sub\online.cs and not-matched.txt containing needle. On this disposable Windows fixture only, mark online.cs Offline and hold it with FileShare.None. With `*.cs` and blank content require both CS rows, including the offline path with null Hits, zero reads, zero errors and zero CloudSkipped. With content `needle` require Checked 3, Scanned 1, Found 1, CloudSkipped 1 and zero errors, binary or link skips. Direct preview of the locked offline path must return an OnlineOnly notice, empty text and no hits. Release the lock and restore attributes in finally.

**ExplicitFileAndChangedAvailability.** Search an explicit single.cs containing needle. Verify a local hit. Set Offline on this synthetic file, then require preview and fresh path inspection to report OnlineOnly. Content search with one worker skips one, reads and finds zero, with no errors. Changing the name mask to `*.xml` yields no results. Restore normal attributes in finally, then check that preview again finds one hit and inspection returns Local.

### RealWindowSearchAndNavigation

Implement this final test in `WindowTests.cs`, marked STA and NonParallelizable. Use a real WPF window. This is also the visual acceptance fixture.

1. Create a fresh temporary folder with prefix `TextSearchV3Window-`. Create App in explicit-shutdown mode. Save the previous synchronization context and install a DispatcherSynchronizationContext for the app's dispatcher **before raising any async click**. Initialize application resources. Save temporary preferences with an empty editor path to `prefs.json` in that folder and instantiate MainWindow with this settings path. Do not run a second startup window.
2. Set manual positioning, left and top −10000, width 1080, height 660, no taskbar entry and no activation. Show the window. Write Other.txt containing `exception` and MessageWindow.cs with the following lines, LF endings and one final LF. The line numbers in the left column are annotations. Omit them and the separating space when writing the fixture. Lines 2 and 9 are empty.

```text
01 using System;
02
03 public class MessageWindow
04 {
05     public void Open()
06     {
07         throw new InvalidOperationException();
08     }
09
10     // Another exception
11 }
```

3. Resolve named controls via FindName. Set Roots to the fixture path, Names to `*.cs` and ContentTerm to `exception`. Raise the Start button’s routed Click event. Pump the dispatcher to ApplicationIdle and sleep about 10 ms between checks. Allow at most 10 seconds for **both** Start and Next to be enabled. A plain blocking wait can deadlock UI continuations.
4. Require exactly one Results row. HitInfo reads `1 / 2`, Viewer is read-only, its syntax definition is non-null and the caret is on line 7. Click Next twice, observing 10 then 7. Click Prev twice, observing 10 then 7. On failure include Notice text.
5. Update the layout. If environment variable `TEXTSEARCH_TEST_IMAGE` is set, render the actual client content at its actual width and height to a 96-DPI Pbgra32 RenderTargetBitmap, then PNG-encode to that path. Expect a selected pale-blue row, left Location and Hits columns, right line 7 lightly shaded, embedded Exception in green and line 10’s lowercase exception in gold. Current filename MessageWindow.cs, hit indicator 1 / 2, status Completed. Do not compare elapsed time or the temporary directory name.
6. After the optional image capture, mark the synthetic MessageWindow.cs Offline. Verify fresh inspection reports OnlineOnly. Raise the OpenEditor click from the previously local selection and require a notice and disabled editor. Clear content and search again. Wait for auto-preview to settle. The one matching row remains with an empty viewer, Online-only notice, disabled editor and Next, and `0 cloud skipped`. Restore the content query and search. Expect no rows and `1 cloud skipped`. Restore normal attributes in finally, rerun and require editor and navigation enabled and Notice collapsed. Use the same dispatcher wait with a timeout for every search.
7. In finally close the window, shut down the application, restore the previous synchronization context and delete only this test's temporary data. Do not run external editor, Explorer or clipboard actions in this fixture.

## 12. Build and package

### Restore, build and test

From the directory containing `TextSearchV3.slnx`, run each command separately in an approved terminal such as Windows Command Prompt. Check that each command succeeds before continuing.

```text
dotnet --list-sdks
dotnet --list-runtimes
dotnet restore .\TextSearchV3.slnx
dotnet build .\TextSearchV3.slnx -c Release --no-restore
dotnet test .\Tests\Search.Tests.csproj -c Release --no-build --logger "console;verbosity=normal"
```

For the optional screenshot in section 11, open a fresh Command Prompt in the solution directory after building. Enter `set "TEXTSEARCH_TEST_IMAGE=%CD%\Tests\bin\window.png"` before running the test command in that window. Close that window afterward to discard the temporary setting. If the desktop session is unavailable, report the UI test as unverified. A subset of the tests is not a complete pass.

### Publish the Windows x64 folder

Run this command directly from the same solution directory. Use a clean output directory so the release contains only the current build.

```text
dotnet publish Desktop/TextSearchV3.csproj -c Release -r win-x64 --self-contained true -p:DebugType=None -p:DebugSymbols=false -o artifacts/TextSearchV3-win-x64
```

After a successful publish, keep the entire self-contained output folder together. The executable must start at the caller's permission level without an installer or service.

### Assemble and verify the ZIP

1. Open `artifacts\TextSearchV3-win-x64\TextSearchV3.runtimeconfig.json` and `Desktop\obj\project.assets.json` in a text editor. Locate `runtimeOptions.includedFrameworks` in the first file and the `packageFolders` paths in the second. In File Explorer, create a `licenses` subfolder inside the published folder.
2. For every item in `runtimeOptions.includedFrameworks`, find the first existing folder under the package cache roots matching `{framework.name}.Runtime.win-x64\{framework.version}`. Use the published version. Expect the core and Windows desktop runtime packs. Report a missing runtime package as an error.
3. Copy the first matching LICENSE* file to `licenses\{framework.name}-LICENSE.txt`. If present, copy THIRD-PARTY-NOTICES.TXT to `licenses\{framework.name}-NOTICES.txt`. Copy the AvalonEdit notice below into `licenses\AvalonEdit-LICENSE.txt` and the new README.md into the published root.
4. In File Explorer, open `artifacts`, select the `TextSearchV3-win-x64` folder itself and use the ZIP compression action. Save `TextSearchV3-win-x64.zip` alongside the folder. The archive must contain `TextSearchV3-win-x64/TextSearchV3.exe` with the rest of the published files.
5. Extract the ZIP into an empty verification directory. Compare the extracted files and file count with the published folder. Check that `TextSearchV3.exe`, `TextSearchV3.dll`, `ICSharpCode.AvalonEdit.dll`, `coreclr.dll`, `PresentationFramework.dll`, the runtime configuration, license files and README are present. No separate search-core assembly should be needed. Use an approved checksum utility to record the ZIP's SHA-256 if available. Report any checks you could not perform.

### README and dependency notice

Write a user guide covering full extraction and startup, first search, mask examples, matching and scope, shortcuts, settings file location and plaintext retention, history clearing, worker and preview limits, always-on cloud protection, cloud skip counts, folder metadata traffic, unsupported formats, error handling, editor templates, test and publish commands and the file structure. Include `dotnet run --project Desktop/TextSearchV3.csproj -c Release` for development. Note that a managed computer can restrict unsigned programs even if they request no elevation.

Use the following third-party notice as the contents of `AvalonEdit-LICENSE.txt`. The attribution URL is part of the notice. The build does not need to visit it.

```text
AvalonEdit 6.3.1.120
https://github.com/icsharpcode/AvalonEdit
MIT License

Copyright (c) 2000-2025 AlphaSierraPapa for the SharpDevelop Team

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

### If a check fails

| Symptom | Check first |
| --- | --- |
| Duplicate entry point or duplicate window members | Remove leftover template classes or manual Main from the new project. Let WPF generate its partial classes. Verify XAML class names and the single application namespace. |
| The first content mode behaves like a wildcard | Content dropdown index 0 maps to enum 1. Filename index 0 maps to enum 0. Scope appears only at content index 3. |
| Scans stall after hundreds of files | Start consumers while traversal runs. Keep the result timer running while awaiting workers. Pass the cancellation token to every blocking queue or gate operation. |
| Whole-file AND misses a match split across lines | Store separate current-line and accumulated flags. Evaluate file acceptance after the final line. |
| Search and preview disagree about a stable file | Use one shared scanner. Check CRLF split across buffers, 1-based columns, duplicate term handling, polarity, and the 50,000-position cap. |
| UI test crashes on a cross-thread access or times out | Run on STA, install the dispatcher synchronization context before clicks and pump messages until both the run and asynchronous preview complete. |
| Editor launches at the wrong line | Read the caret at launch time, keep argument quotes and substitute the file path last. |
| Runtime pack or license missing during packaging | Match includedFrameworks names and versions against the restored packageFolders. Publish for win-x64 before packaging. |

## 13. Final review

Use these checks after the automated suite. Record which checks were actually performed. Use disposable sample files and an isolated test profile when testing persistence.

- [ ] The solution contains one WPF project, one NUnit project and one handwritten application C# file. Both XAML files compile. Titles, namespace, settings folder, assembly and ZIP consistently use `TextSearchV3`.
- [ ] The 38 baseline cases pass with zero skipped. Compare the real-window capture to section 8. The preview and list stay usable at 1080 × 660 and at the default size. Drag the divider and check both minimum widths.
- [ ] With fresh settings, the search starts with two workers, recursion on, filename `*`, plain text, both case switches off, no exclusions and no automatic search. The Scope selector appears only for Boolean content.
- [ ] Run the section 6 fixture. Try an invalid expression after a successful run and verify the prior results survive. Try a valid zero-result search and check the empty view.
- [ ] Search enough small files to exceed both queues. While running, select rows rapidly, pause and cancel. Check that older preview tasks never replace the latest file, pending rows are retained, and a subsequent search starts normally.
- [ ] Verify filter replacement versus favorite restoration, duplicate-name confirmation, Clear history, worker changes and reload. Confirm no source file contents are saved in the settings JSON.
- [ ] With an approved installed editor, verify a file path containing spaces and opening at a manually chosen caret position. If unavailable, report that only argument construction was tested.
- [ ] Verify the ZIP contents. On a standard Windows account, extract the entire ZIP to a writable location, start the packaged executable, confirm the title, run a sample search and close normally. Check that the runtime loads from the published folder. Report any test not performed.
- [ ] Return the new solution, single application C# file, test results, portable executable and ZIP locations. State any differences explicitly. Do not claim byte-identical binaries or a successful run on a computer you did not test.
