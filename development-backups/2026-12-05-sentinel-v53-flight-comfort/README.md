# Fractured Dominion stage — 5 December 2026

**Sentinel SC741 v53, flight comfort and automatic Command Centre connection.**

This is a dated development checkpoint, published to the existing public
repository at the owner's explicit request. Keep this directory unchanged;
create another named stage for later work. Website files and shared root assets
are independent of these backups.

## Included

- Complete committed game-project history in a self-contained Git bundle:
  code, design briefs, concept artwork, editable models, PBR maps, exports and
  generation scripts, including earlier revisions and their original labels.
- 39 supplied Sentinel design source/export/preview files from Asset Studio.
- Command Centre source, tests, launcher and documentation, including automatic
  saved-tunnel startup. Credentials and local application settings are excluded.
- Readable current game source/design documents and selected actual-game previews.
- Verification reports: 144 game tests and 71 Command Centre checks passed;
  imported Sentinel, rendered combat and flight, and asset validation checked.

Unapproved older assets remain development studies. Inclusion in a backup does
not make them finished or approved art. Preserve their attribution records.

## Restore

Download or clone this repository with **all numbered archive parts**. Python
3.11+ and Git must be installed. Run the following from this stage directory:

```powershell
python restore_checkpoint.py G:\Codex\Restored-Fractured-Dominion
```

Choose a new or empty destination. The script checks every part and complete
archive, verifies the Git bundle, restores the exact tagged game commit and
extracts the Asset Studio history and Command Centre code into separate folders.
The game checkout starts at the checkpoint tag; create a branch before editing.
Run the restored game's setup instructions to obtain dependencies/engine files.

Generated caches, engine installations, compiled builds, player/account saves,
private tunnel profiles and encrypted credentials are deliberately excluded.
The numbered parts are storage chunks, not individually usable models.

A `BACKUP_COMPLETE.json` file records the final verified archive inventory.
Until that file is present, publication may still be in progress.
