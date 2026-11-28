# Encoding Guard & Code Quality

## Encoding Standard

- All source files under `src/` (`.cs`, `.xaml`, `.csproj`) MUST be **UTF-8 without BOM** with CRLF line endings (enforced by `.gitattributes`).
- Never convert source files to UTF-16 or introduce BOMs or double-encoded mojibake.
- Run `.\scripts\check-encoding.ps1` after edits to verify 0 BOMs, 0 stray `U+FEFF`, and 0 mojibake.

## Clean Code & Modularity

- Follow Single Responsibility Principle (SRP): isolate OS/registry logic in `Services/` (e.g. `Services/ActionCenter/`), keeping `Views/` focused on UI and bindings.
- Keep files focused and readable (avoid monolithic >1000-line files; split into partial classes or services when a module grows).
- Wrap all OS/Registry/WMI/File I/O calls in `try/catch` with structured `Log(...)` diagnostics.
- Preserve existing comments and documentation unrelated to your changes.
