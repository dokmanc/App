# Copilot Instructions

## C# Code Style

- Follow the repository's `.editorconfig` for all C# code.
- Read the applicable `.editorconfig` settings before generating or editing C#.
- Respect StyleCop, Roslyn, and ReSharper preferences configured there.
- Do not change `.editorconfig` unless explicitly requested.
- Preserve existing code and comments when making formatting changes.
- Use configured analyzers to verify changes when available.

## Code Comments and Documentation

* Write comments that explain intent, rationale, non-obvious behavior, or important constraints rather than simply restating the code.
* Avoid trivial, redundant, or circular comments that merely repeat the name or purpose of the element being documented.
* Do not generate comments solely to satisfy documentation requirements when they add no meaningful information.
* Prefer class-level documentation for behavior, responsibilities, or concepts shared across multiple methods.
* Avoid repeating class-level explanations in individual method comments.
* Use method-level documentation only to describe behavior, parameters, return values, exceptions, or constraints specific to that method.
* Keep comments concise, meaningful, and focused on information that is not readily apparent from the code itself.
* When XML documentation is required by configured analyzers, provide concise, meaningful documentation at the appropriate level without unnecessary repetition.