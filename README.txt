WeMaps

A small native Windows mind-map editor, part of the local WeSuite workspace.

Run WeMaps.exe and choose an installation folder or portable mode.
The shared workspace defaults to %LOCALAPPDATA%\WeSuite and can be selected in setup.
It contains profile/, notes/, maps/, shared/ and apps/. Either app works alone.

Write directly in a topic. The + beside it or Tab creates a branch. Enter finishes
the idea and starts a sibling; Ctrl+Enter just finishes. F2, double-click or typing
on a selected topic edits it in place. Escape cancels an unfinished idea.
Shift+Enter inserts a line while editing. Drag nodes and branches to move them;
drop a branch on another node to reparent it. Mouse wheel zooms; drag empty space
to pan. Ctrl+Z/Ctrl+Y undo and redo map changes. Ctrl+F searches.
Ctrl+Alt+M shows the app. Nota keeps its double-right-Ctrl gesture.
Right-click a map or node for contextual actions. Paste/drop images onto a node.

Linked notes require a WeSuite-compatible Nota build (the existing 1.1.0 release
does not contain the bridge). Use Link a Nota note or Add to Nota. Changes to
text, completion and images are shared. Layout and branch color belong to the map.
Deleting a map removes its references; it does not erase the notes in Nota.

Files use Windows DPAPI for the current Windows user. Back up the entire workspace
while both apps are closed. Copying these encrypted files to a different PC is not
a supported account transfer. No cloud account, service or GitHub token is needed.

Published stable GitHub releases on main are app updates. The release title is
the version. Updates check in the background, verify the package and preserve data.
The sidebar version checks manually; the info button shows release notes.
Offline use continues if GitHub is unavailable.

This is a development build. No stable release is published by packaging.
