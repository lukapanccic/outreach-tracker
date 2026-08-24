# Data format

Outreach Tracker stores everything in five JSON files under `<root>\outreach-app\data\`.
**Every file has exactly one writer.** Automation scripts (or you, by hand) write
`kandidati.json` and `poruke.json`; the app only reads them. The app writes
`kontakti.json`, `oglasi.json` and `app.json`; nothing else should touch them.
This split means the two sides can never race or overwrite each other — the
only real failure mode in an earlier, single-file version of this app.

```
root/
├── outreach-app/
│   ├── OutreachTracker.exe
│   └── data/
│       ├── kandidati.json   ← written by you / automation, read by the app
│       ├── poruke.json      ← written by you / automation, read by the app
│       ├── kontakti.json    ← written by the app
│       ├── oglasi.json      ← written by the app
│       └── app.json         ← written by the app (internal bookkeeping)
├── outreach/                 (optional legacy markdown source, see below)
└── 2026-08-24-ad-13-.../      one folder per ad, matched by date + "ad-NN" prefix
```

The app also auto-detects `root` by walking up from its own `.exe` location,
or by checking a remembered path in `%AppData%\OutreachTracker\root.txt`, or
by asking you to pick a folder on first run.

## Written by you (or a script) — the app only reads these

### `kandidati.json` — new companies to reach out to

On startup the app imports every entry into `kontakti.json` and assigns it a
permanent id. You can freely append to the end of the list; entries you've
already deleted inside the app are tracked internally and won't come back
even if they're still sitting in this file.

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

| Field | Meaning | Required |
|---|---|---|
| `firma` | Company / contact name | yes |
| `nalog` | Instagram handle or phone number | yes |
| `kanal` | One of `Instagram DM`, `Poziv`, `Poziv, pa mejl`, `Poziv, pa Viber`, `Viber`, `Mejl`. Determines which time slot the contact lands in on the **Raspored** screen. Defaults to `Instagram DM`. | no |
| `izvor` | Where you found the lead (free text, kept but not used by the app) | no |
| `napomena` | Free-text note | no |
| `datum` | `yyyy-MM-dd`. Defaults to today. | no |

### `poruke.json` — outreach message text per company

Shown next to the matching contact. Matched first by `nalog`, then by `firma`.

```json
{
  "poruke": [
    {
      "firma": "Woodmaster",
      "nalog": "@woodmaster_banja_luka",
      "kanal": "Instagram DM",
      "datum": "2026-08-24",
      "tekst": "Dobar dan, vidio sam kuhinju koju ste objavili...\n\nDrugi red."
    }
  ]
}
```

## Written by the app — scripts should only read these

### `kontakti.json` — contact state

```json
{
  "kontakti": [
    {
      "id": 1,
      "datePrepared": "2026-08-20",
      "firma": "Woodmaster",
      "nalog": "@woodmaster_banja_luka",
      "kanal": "Instagram DM",
      "status": "pripremljeno",
      "sentDate": "",
      "followUpSentDate": "",
      "response": "",
      "messageFile": ""
    }
  ]
}
```

`status` is one of `pripremljeno` (drafted), `poslato` (sent), `odgovorio`
(replied), `odbio` (declined), `gotovo` (done). `id` is permanent and never
reused. Dates are `yyyy-MM-dd`.

The app has an English/Serbian language toggle in the sidebar, but it only
translates what's displayed — `status` and `kanal` are always stored using
the Serbian values above, in both languages, so scripts never need to care
which language the app is currently showing.

## Per-machine settings (not part of the shared data)

Language, theme, and the daily/weekly goals and follow-up/stale thresholds
shown in **Settings** are stored separately in `%AppData%\OutreachTracker\`
(`lang.txt`, `theme.txt`, `settings.json`), not in `outreach-app\data\`.
They're a personal preference for the machine the app runs on, not part of
the shared outreach data — nothing under `outreach-app\data\` depends on
them.

### `oglasi.json` — ad performance numbers and publish state

```json
{
  "objavljenoDo": 12,
  "oglasi": [
    {
      "number": 1,
      "name": "ad-01-example",
      "results": {
        "pregledi": "592",
        "nepratioci": "83",
        "lajkovi": "18",
        "komentari": "0",
        "podijeljeno": "1",
        "sacuvano": "0",
        "posjete": "36",
        "pratioci": "8",
        "linkovi": "3",
        "poruke": "0",
        "read": "part of the follows and visits is from friends",
        "angle": "website answers the most common questions potential customers have",
        "format": "single image",
        "hook": "\"how much does it cost, send us a DM\"",
        "cta": "request a quote",
        "postedAt": "around 12pm",
        "leads": "0"
      }
    }
  ]
}
```

`objavljenoDo` is the highest ad number actually published (equivalent to a
line like `OBJAVLJENO DO: ad-12` in the old markdown format). An ad folder
whose number is higher than `objavljenoDo` is a finished-but-unpublished ad
waiting in the queue; a number below it counts as published. The free-text
fields (`read`, `angle`, `format`, `hook`, `cta`, `postedAt`, `leads`) are
never touched by the app's own logic beyond save/load — they're yours.

### `app.json` — internal bookkeeping

```json
{
  "verzija": 2,
  "sljedeciId": 9,
  "vidjeniKljucevi": [
    "woodmaster|@woodmaster_banja_luka"
  ]
}
```

Tracks the next contact id and every `firma|nalog` key the app has ever
imported from `kandidati.json`, so a deleted contact doesn't silently
reappear the next time the app reads that file. Don't edit this by hand.

## Ad folders

Each ad lives in its own dated folder directly under `root`, matched by
`yyyy-MM-dd-ad-NN-<slug>`:

```
2026-08-24-ad-13-website-vs-instagram/
├── ad-13-website-vs-instagram-caption.txt
├── slide-1.png
├── slide-2.png
└── ...
```

The app reads the `*caption*.txt` file and every `*.png` in the folder for
preview; `*.html` files (excluding ones starting with `_`) are counted as
slides. It never writes into this folder except when you edit the caption
from the **Oglasi** screen.

## Legacy markdown fallback

Older setups kept everything in `outreach\outreach-tracker.md`,
`outreach\poruke\*.md` and `results.md` instead of JSON. The app still reads
these as a fallback **only** for a record that has no JSON equivalent yet —
it never writes to them. If you're starting fresh you can ignore this
entirely and just use the JSON files above.
