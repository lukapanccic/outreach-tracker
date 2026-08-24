# Outreach Tracker

[![Build](https://github.com/lukapanccic/outreach-tracker/actions/workflows/build.yml/badge.svg)](https://github.com/lukapanccic/outreach-tracker/actions/workflows/build.yml)

A small Windows desktop app for tracking cold outreach (Instagram DMs, calls, emails)
and Instagram ad performance for a one-person business. It reads and writes plain
JSON files sitting next to it — no database, no server, no account.

It exists because spreadsheets don't tell you who's overdue for a follow-up, and
markdown files don't stop you from double-booking a phone call slot. This does both,
plus a few safety rails so a wrong click can't silently lose a day of outreach work.

![Today screen](docs/screenshots/raspored-en.png)

## Features

- **Today queue** — everyone who needs a message or call today, grouped into time
  slots (Instagram DMs in the evening, calls to companies Tue–Thu mornings, calls to
  tradespeople in the early morning or after 5pm, weekends off). The queue is derived
  automatically from each contact's channel and business type — nothing to schedule
  by hand.
- **Overview dashboard** — sent today / this week against a daily and weekly goal,
  response rate, who's waiting for a follow-up, who's been sitting prepared too
  long without being sent, and a one-line ad summary. Goals and the follow-up /
  stale thresholds are editable from **Settings** in the sidebar.
- **Contacts** — a filterable, searchable table with the outreach message shown right
  next to the row. Rows needing a follow-up are highlighted red; stale drafts are
  highlighted yellow.
- **Ads** — one screen per ad: slide preview, caption editor, and performance fields
  (views, likes, saves, profile visits, follows, link taps, DMs). Automatically
  computes **messages per 1000 views** — the one honest way to compare ads, since raw
  view counts just reward whatever the algorithm pushed harder.
- **English / Serbian toggle** — the whole interface switches language from a button
  in the sidebar; your data's language never changes.
- **Light / dark / system theme** — a second button cycles Light → Dark → follow
  Windows automatically; also themes the window's title bar on Windows 10/11.
- **Undo** — Ctrl+Z reverts the last 30 changes, including anything written to disk.
- **Confirmation on every destructive action**, with the button focused by default
  set to Cancel on anything dangerous (delete, unpublish, etc).

<table>
<tr>
<td><img src="docs/screenshots/pregled-en.png" alt="Overview screen" width="440"></td>
<td><img src="docs/screenshots/kontakti-en.png" alt="Contacts screen" width="440"></td>
</tr>
<tr>
<td><img src="docs/screenshots/oglasi-en.png" alt="Ads screen" width="440"></td>
<td><img src="docs/screenshots/raspored-sr.png" alt="Today screen, Serbian" width="440"></td>
</tr>
<tr>
<td><img src="docs/screenshots/kontakti-en-dark.png" alt="Contacts screen, dark theme" width="440"></td>
<td><img src="docs/screenshots/oglasi-en-dark.png" alt="Ads screen, dark theme" width="440"></td>
</tr>
</table>

## How it fits together

Outreach Tracker doesn't hold any data itself — it's a view onto a folder you control:

```
your-root/
├── outreach-app/
│   ├── OutreachTracker.exe
│   └── data/                  ← the app's database, see docs/DATA_SCHEMA.md
├── outreach/                   (optional legacy markdown, read-only fallback)
└── 2026-08-24-ad-13-.../       one folder per ad: caption + slides
```

The app auto-detects `your-root` on first run (or asks you to pick a folder) and
remembers it. Every file under `outreach-app/data/` has **exactly one writer**: a
small set of files are meant to be appended to by you (or a script/automation) and
only read by the app; the rest are written by the app and should only be read
elsewhere. That split is what makes it safe to have something else — a script, a
scheduled task, an LLM prompt — feeding it new leads without ever racing the app's
own writes. Full format and examples: **[docs/DATA_SCHEMA.md](docs/DATA_SCHEMA.md)**.

A minimal example of the one file you're expected to hand-edit or generate,
`kandidati.json` (new leads to reach out to):

```json
{
  "kandidati": [
    {
      "firma": "Woodmaster",
      "nalog": "@woodmaster_banja_luka",
      "kanal": "Instagram DM",
      "izvor": "lokal.ba",
      "napomena": "11k pratilaca, nema sajt",
      "datum": "2026-08-24"
    }
  ]
}
```

The app picks this up on next launch, assigns it a permanent id, and it shows up in
the Today queue and Contacts table automatically. A ready-to-copy example also lives
at [`primjer-kandidati.json`](primjer-kandidati.json).

## Getting started

**Requirements:** Windows, [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```
cd source
build.bat
```

This publishes a single-file `OutreachTracker.exe` into the project root. Run it,
point it at a folder (or let it auto-detect one containing `outreach-app/data/` or
dated `ad-NN` folders), and it creates an empty database there if none exists yet.

No install, no config beyond that folder — everything else lives in the JSON files
described above.

## Project layout

```
source/            C# / WinForms source (.NET 8, single project, no external deps)
docs/               data format reference + screenshots
primjer-kandidati.json   example "new leads" file, ready to copy
```

## License

No license file yet — treat this as source-available for reference; ask before reuse
in another project.
