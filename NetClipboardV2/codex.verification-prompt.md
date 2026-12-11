Perform an independent technical audit of the NetClipboardV2
implementation in this working directory.

The application was reconstructed from these two specifications:

- REBUILD_SPEC.claude.md
- REBUILD_SPEC.codex.md

Read both specifications completely and independently inspect all
generated source code, project files, XAML layouts and tests.

Do not rely on the previous agent's verification report or claims
of completeness.

Compare the actual implementation against every requirement in both
specifications.

Pay particular attention to subtle behavioral differences, missing
features, Win32 interoperability, unmanaged memory management,
clipboard handling, focus management, paste targets, database
compatibility and edge cases.

Build the solution and run the tests yourself.

Produce a detailed findings report grouped by severity, including
the relevant specification sections, source file names and line
numbers, expected behavior, actual behavior and recommended corrections.

Clearly distinguish confirmed defects from potential concerns.

Do not modify any files during this review.