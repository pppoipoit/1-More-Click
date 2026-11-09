# 1MoreClick

**Utilities & Automation Tools for Technicians**

> "1 More Time, No More Click" — do it once, done.

## What is this?

Windows Desktop app that combines tools technicians use daily.
No more digging through menus — one click, done.

## 5 Features

| Tab  | Name           | Function                                 |
| ---- | -------------- | ---------------------------------------- |
| 0    | Startup        | Theme selector / entry hub               |
| 1    | Utilities      | Open system tools fast                   |
| 2    | Locations      | Open frequent folders + BitLocker export |
| 3    | Configuration  | Toggle Windows settings via Registry     |
| 4    | Auto-Installer | Queue and install programs automatically |

## Requirements

- Windows 10 / 11
- .NET Framework 4.8
- Must run as Administrator

## Windows 7 Support Note
Windows 7 (x64) is supported via app-local deployment: the down-level UCRT `api-ms-win-*.dll` API-set shims from KB2999226 are shipped beside `1MoreClick.exe` in `Portable/` so the loader can resolve them on unpatched Windows 7 machines. These are plain forwarder shims — on Windows 10/11 they are inert (the OS API-set schema resolves them) and do NOT shadow the system CRT.

> `api-ms-win-core-file-l1-2-1.dll` (Windows 8+ API-set contract) is now shipped as an app-local forwarder DLL beside `1MoreClick.exe` (see CHANGELOG / TODO). On Windows 10/11 the OS API-set schema resolves the contract before file search, so the app-local file is inert — zero risk. On Windows 7 the loader falls back to file search and picks up the forwarder.

For Windows 7 32-bit (x86), copy `env\ucrt_x86\*.dll` next to `1MoreClick.exe` once.

## For Developers

See docs/architecture.md for project structure.
See CLAUDE.md for AI context.