# WeMaps

A small native Windows mind-map editor in the same family as [Nota](https://github.com/sean-pegoraro-sorgetech/Notes).
Create branches, connect your notes and keep everything on your PC. Built with
WPF and .NET Framework 4.8; no embedded browser, cloud account or resident server.

## The shared workspace

The default location is `%LOCALAPPDATA%\WeSuite`:

| Folder | Contents |
| --- | --- |
| `profile/` | One local profile: name, picture and stable ID |
| `notes/` | Shared note records; the compatible Nota archive lives in `notes/conversations/` |
| `maps/` | Mind-map documents and their layout |
| `shared/` | Encrypted attachments, deduplicated by content |
| `apps/` | Per-app preferences, installation discovery and local open requests |

Either app works alone. Install the other later and select the same workspace to
reuse the profile and linked content. The installer lets you choose the workspace
and application directories. Portable mode can use this PC's common workspace or
a separately selected folder. Uninstalling WeMaps keeps the shared data.

## Editing maps

- Write directly in the central topic when creating a map.
- The **+ beside a topic** creates a branch; **Tab** does the same while writing.
- **Enter** commits the current idea and starts a sibling (a first branch from the
  central topic). **Ctrl+Enter** finishes without starting another idea.
- **F2**, double-click, or typing on a selected topic edits it in place.
- **Shift+Enter** inserts a line; **Escape** cancels an edit and removes an empty
  unfinished branch. Click elsewhere to finish editing.
- Branches arrange around their measured subtree sizes. The viewport pans only
  when the current idea would leave the visible area.
- Drag a node to move its branch. Drop it on another node to change its parent.
- Manual positions are preserved when editing. **Map actions → Arrange branches**
  returns the map to automatic spacing.
- Drag empty space to pan; use the wheel to zoom around the pointer.
- Collapse branches with the small control below a topic. Search supports Enter
  to move to the next result, and explicitly reports when there are no matches.
- Topic actions stay beside the selection. Map-wide actions are in the title bar;
  zoom and undo/redo stay at the bottom. Unavailable history actions are disabled.
- Paste/drop images, complete nodes, and undo/redo map layout and local edits.
- Rename, pin and drag maps in the collapsible, resizable sidebar.
- **Ctrl+Alt+M** shows WeMaps. Nota retains its double-right-Ctrl shortcut.
- A compact window and an independent always-on-top switch keep maps nearby.

The title bar, icons, menus, themes and short animations follow Nota's quiet visual
language. Settings include Italian/English, nine themes, advanced colors and
reduced motion. Language changes take effect on the next launch.

## Nota integration

**Requires the compatible Nota WeSuite bridge. Nota 1.1.0 does not contain it.**
The bridge is developed separately in Notes on `codex/wesuite-bridge`; publishing
WeMaps does not automatically publish or install a Nota update.

Use **Link a Nota note** in WeMaps, **Add to Nota** on a map node, or **Add to
WeMaps** in Nota. Linked text, images and completion are editable from either app.
Map geometry and branch colors remain local to the map. Quotations are preserved
as note content; quotation formatting is not a map editor feature.

The shared record remains available when the other app is closed or uninstalled.
Notes created for Nota while it is absent are imported when the compatible app
opens. Only personal notes are bridged: other people's chat messages are not
made editable through WeMaps.

Map references protect linked notes from automatic retention. Deleting a map/node
removes its reference, without deleting another app's content. Detaching creates
an independent map copy. Undoing a map change does not rewind a shared note edited
by another app. Concurrent writes use revisions; conflicting text is kept rather
than silently overwritten. Nota preserves a local conflict as an additional note;
WeMaps leaves the editor draft open for resolution.

The bridge's first normal launch can copy a legacy Nota archive into WeSuite after
checking that its original instance is closed. It verifies the copy and retains
the source archive. It does not merge multiple pre-existing archives. The legacy
chat identity and trust certificates are retained; the shared display profile is
distinct from device transport credentials.

## Storage and privacy

Records use compressed JSON inside versioned `.wedata` envelopes protected with
Windows DPAPI. Attachments use encrypted `.webin` files. Writes use a cross-process
file lock, revision checks, flushed temporary files and atomic replacement. A
previous committed record is retained for recovery. Unsupported future schemas
are rejected before writing. There is no shared application secret in the binary.

The protection belongs to the Windows user. Copying an encrypted workspace to a
different PC is not an account transfer; password-protected cross-PC export is not
implemented. Back up the entire workspace with both apps closed. A custom file
extension is not the security boundary. LAN map collaboration is not part of this
initial app.

## Releases and installation

Repository commits alone are not updates. A **published stable GitHub release**
whose tag belongs to `main` is an update; its **release title** supplies the version
(for example `0.1.0`). The workflow builds:

- `WeMaps-Setup.zip` — installer executable and required .NET configuration;
- `WeMaps-portable.zip` — app executable, configuration and short guide;
- `WeMaps-update.zip` — package for automatic updates;
- `SHA256SUMS.txt` — package checksums.

At startup the app checks asynchronously, verifies the GitHub asset digest, package
contents, product identity and version, and stages the update separately. A helper
replaces the app and restores old binaries if startup fails. Open editors/settings
defer the automatic restart; the sidebar exposes progress and a retry/restart
button. The version and info button are in the same sidebar footer. Offline use
does not depend on GitHub, and no GitHub token is embedded.

Nota and WeMaps have independent versions. The initial storage protocol is **1**.
Publish their compatible releases separately; an old Nota never gains integration
just because WeMaps was installed.

## Build and checks

On Windows with .NET Framework 4.8:

```powershell
./Build.ps1
./Test.ps1
./Test-UI.ps1
./Test-Window.ps1
./Test-Updates.ps1
./Test-Interaction.ps1
./Test-Native.ps1
./Test-Restart.ps1
./Package.ps1 -ReleaseName 0.2.0
```

The compiler and WPF references come from Windows' framework installation. The app
does not need Node, Electron or a NuGet restore. Outputs are in `work/` and `dist/`.
Native tests create a separate Windows desktop that is never displayed; they do
not operate the user's desktop. UI tests render synthetic maps offscreen.

The shared source lives in `shared/Workspace.cs`. Nota vendors the exact same file;
compare its SHA-256 before changing the protocol. Compatibility fixtures cover
both directions, conflict preservation, offline creation and note retention.

See [the design](docs/superpowers/specs/2026-12-11-wesuite.md) and
[implementation plan](docs/superpowers/plans/2026-12-11-wesuite.md).
