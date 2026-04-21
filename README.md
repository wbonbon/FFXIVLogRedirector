# FFXIV Log Redirector

A lightweight Dalamud plugin that intercepts character chat log generation (`Documents\My Games\FINAL FANTASY XIV - A Realm Reborn\FFXIV_CHR*\log\000000*.log`) and transparently redirects it to the Windows `NUL` device. 

This completely prevents log files from being written to your disk, successfully mitigating issues where cloud storage services (like OneDrive) continuously attempt to sync these rapidly changing files, while avoiding any invasive file access locking that could lead to game crashes.

## Features
- Low level `kernel32!CreateFileW` hooking using Dalamud APIs.
- Zero disk I/O overhead for chat logging.
- Memory leak protections mapping strings natively.

## Installation
1. Compile the plugin using `.NET 10.0` or later (`dotnet build -c Release`).
2. Move the built `LogRedirectorPlugin` folder to your XIVLauncher `devPlugins` directory.
3. Enable developer plugins in XIVLauncher and load it.

## Limitations
- If loaded **after** the character is already logged in, the active chat log might already have a reserved native file handle before the plugin could hook `CreateFileW`. Ensure it loads at startup naturally for complete suppression.

## License
MIT
