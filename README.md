# City of Heroes Tools

This repository contains Node.js utilities and text/build data for managing a
Homecoming account, character roster, badges, and local game files. It is
primarily written for Windows and assumes the game is installed under
`C:\games\Homecoming` or `E:\games\Homecoming`.

## Setup

Use Node.js 20.12 or newer because the account utility uses
`node:process.loadEnvFile`.

Create a `.env` file in the repository root:

```text
ACCOUNT=your-account-name
```

The account name is used for:

- `C:/games/Homecoming/accounts/<account>/playerslot.txt`
- `E:/games/Homecoming/accounts/<account>/...`
- console output that generates player-slot records

Most scripts have no npm dependencies. Run them directly with `node`.

## JavaScript files

### Root utilities

| File | Purpose |
| --- | --- |
| [`account.js`](account.js) | Loads `.env`, requires `ACCOUNT`, and exports the account name for scripts that need it. |
| [`readToons.js`](readToons.js) | Shared roster parser. Reads `playerslot.txt.alpha.withclass`, extracts character name, archetype, sort group, primary/secondary powers, and level, and exports a `readToons()` function. |
| [`classes.js`](classes.js) | Sorts the roster using class and sort-order metadata from `readToons()`, assigns numeric player-slot positions, and prints `playerslot.txt` records to standard output. |
| [`powers.js`](powers.js) | Lists characters filtered by class and/or primary and secondary powers. Supports `class=`, `primary=`, `secondary=`, `main=`, and `second=` arguments. |
| [`list.js`](list.js) | Lists characters matched by one or more filters: `name`, `class`, `primary`, `secondary`, and `level`. It supports `name=TEXT`, `--name TEXT`, `--help`, and partial case-insensitive text matching. |
| [`missing.js`](missing.js) | Compares character names in `playerslot.txt` and `playerslot.txt.alpha.withclass`, reports names missing from either file, and can be imported or run directly. |
| [`alpha.js`](alpha.js) | Compares the same two roster files for names that occur in only one of them. This is an earlier, simpler variant of `missing.js`. |
| [`badges.js`](badges.js) | Reads the day's Homecoming chat log for the configured account and prints lines whose text ends with “has been selected as new title.” |
| [`copyPlayerslot.js`](copyPlayerslot.js) | Copies `playerslot.txt` to or from the game account directory. Run `npm run get` or `npm run send`; the scripts pass `get` or `send` to this file. |

The npm commands map to:

```powershell
npm run get    # Copy the live player slot file into the repository
npm run send   # Copy the repository player slot file into the live account
```

### Badge utilities

| File | Purpose |
| --- | --- |
| [`badges/badges.js`](badges/badges.js) | Loads `badges/homecoming-badges.json` and searches badge names, including nested name objects, for an ID and display name. Exports `findBadgeId()`. |
| [`badges/app.js`](badges/app.js) | Reads all `.txt` build export files in `badges/`, finds characters missing matching badges, and prints the missing badge names. Run `node badges/app.js "badge name"`. |
| [`badges/copy-build.js`](badges/copy-build.js) | Copies a build export from `C:\games\Homecoming\accounts\araxas\Builds\build.txt` to `\*.txt` in the current directory, using the character name on the first line. The name and destination directory can also be supplied through its exported function. |

Badge text files and `homecoming-badges.json` are the input data for the badge
utilities. `badges/copy-build.js` currently contains a hard-coded account name
and build path; change `SOURCE_PATH` if your account or game location differs.

## Data files

The scripts commonly use these files:

| File | Description |
| --- | --- |
| `playerslot.txt` | Live-format player-slot entries containing account, server, character name, and slot number. |
| `playerslot.txt.alpha.withclass` | Local roster metadata containing character name, class, and sort metadata. |
| `playerslot.txt.*` | Historical, alternate, or working copies of player-slot data. |
| `defaultbind.txt`, `keybinds.txt`, `macros.txt` | Homecoming bind and macro configuration text. |
| `costumes/`, `costumes2/` | Saved costume data. |
| `badges/` | Badge JSON and character build/badge export text files. |

### `playerslot.txt.alpha.withclass` format

Each nonblank line describes one character:

```text
Name                 , archetype, SORT_GROUP, primary power, secondary power, extra data (level)
Chick that is a hero , stalker, CHICKS, dual blades, ninjitsu, P1:P2 (22)
Defender Name        , defender, PLAYING, marine, dual pistol, P1:P2:Yin:Citadel (30)
Tanker Name          , tanker, ZLAST, electric, dark, (23)
```

The comma-separated fields used by the scripts are:

1. Character name
2. Archetype/class
3. Sort group, such as `PLAYING`, `CHICKS`, `STORM`, or `ZLAST`
4. Primary power set
5. Secondary power set
6. Optional extra build text (mostly used for task forces run)

The character level is read from a trailing number, such as `(22)` or `20`.
Unrecognized sort-group values are assigned the fallback sort position `99`.
Spacing, extra build text, and level formatting do not need to be perfectly
aligned, but the name and metadata fields must remain comma-separated.

Run scripts from the repository root unless a script or README section says
otherwise. Several utilities use relative paths and/or hard-coded Windows
locations, so working from another directory can change what files are found.
