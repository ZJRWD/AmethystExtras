# AmethystExtras

Standalone BepInEx 6 plugin for Among Us, designed to complement the official Amethyst 1.2.8 plugin without modifying it.

## Features

- 1.2.8 menu font blur compensation (desktop 1:1 rendering).
- Zoom wheel protection for lobby settings panels and the friends list.
- Meeting departed-player vote fix (no skip-vote marking).
- Menu click-through lock.
- Disable official 1.2.8 force-impostor loophole for <4 players.
- GuardPlus-style detection notifications (kill distance, kill cooldown, invalid kills, sabotage, repair, friend-code checks). Notifications only; no automatic kick or ban.
- Standalone "扩展" panel with emergency actions and manual kick/ban.
- Draggable floating button with persisted position.
- Role guide details and Rewired SetTouchType error suppression.

Explicitly excluded: movement/teleport/wall/out-of-bounds detection, meeting-stuck timer, overhead user tag, leave-reason remapping.

## Install

Copy `AmethystExtras.dll` to `Among Us/BepInEx/plugins/` alongside the official Amethyst DLL.

## Build

Requires .NET 6 SDK and the game's BepInEx interop assemblies. The project uses `GameDir` in `AmethystExtras.csproj` pointing at the Among Us installation; adjust it if needed.

```powershell
dotnet build AmethystExtras.csproj
```

Output: `bin/Debug/netcoreapp6.0/AmethystExtras.dll`.
