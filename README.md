# Tool Nest

Tool Nest is a lightweight Windows desktop app that bundles three everyday tools in one window:

- **Passwords:** save logins, search them by service name, and generate strong random passwords.
- **To-Do:** a simple task list with a collapsible Completed section.
- **Notepad:** a basic notepad application similar to Window's Notepad with multiple open files.

Built with C# and WinUI 3 (.NET 8) using Claude AI.

## Download

Get the latest installer from the [Releases page](../../releases/latest).

1. Download `ToolNest-Setup.exe`
2. Run it. If Windows shows "Windows protected your PC", click **More info → Run anyway** (the installer isn't code-signed).
3. Open Tool Nest from the Start Menu.

## Notes

- Requires 64-bit Windows 10 or 11.
- Your data is stored in `%LocalAppData%\ToolNest`.
- Passwords are stored unencrypted. Don't use this for sensitive accounts.
