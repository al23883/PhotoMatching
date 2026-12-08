# Wornsight

**Seen. Matched. Proven.** Photo-matches a physical football shirt against match photography to work out which match(es) it was worn in, and
writes a report explaining, feature by feature, why each photo does or doesn't match.

## Projects

| Folder | What |
|---|---|
| `src/Wornprint.Core` | Domain entities, the Claude vision client, prompts/schemas, `EvidenceScorer`, image sources (folder now, Getty stub) |
| `src/Wornprint.Data` | EF Core `WornprintDbContext`, migrations, and the pipeline services (fingerprint, library indexer, investigation runner) |
| `src/Wornprint.Services` | Service layer the API calls: `Interfaces/` + `Implementations/` (one service per area), `Models/<Area>/` (every `Api*Request`/`Api*Response`, one per file, plus `ServiceResult`), `Mapping/` (entity → response helpers), `Infrastructure/` (current user, storage paths) |
| `src/Wornprint.Api` | ASP.NET Core controllers (port 5090) that only translate HTTP to service calls, background worker that runs investigations, serves the built frontend from `wwwroot` |
| `web` | Vue 3 + Quasar frontend (dev server on 5174, proxies `/api` to 5090) |
| `tests/Wornprint.Tests` | Unit tests for scoring and candidate selection |

## Setup

1. The Claude API key is set per company, not in configuration: after signing in, an owner or admin opens
   **Company Settings > AI** and pastes the key. It is stored encrypted on the company (ASP.NET Core Data Protection)
   and every AI request for that company's shirts and reports uses it.
2. SQL Server on `localhost`, database `Wornprint`. Migrations are applied automatically when the API starts.
3. Build the frontend once: `cd web && npm install && npm run build` (outputs to the API's `wwwroot`).
4. Run `Wornprint.Api` (Visual Studio, or `dotnet run -c Release --project src/Wornprint.Api`) and open http://localhost:5090.
   For frontend work run `npm run dev` in `web` and use http://localhost:5174.

New migration: `dotnet ef migrations add <Name> --project src/Wornprint.Data --startup-project src/Wornprint.Api`

## How it works

1. **Fingerprint** - the reference photos of the shirt (front, back, sides, close-ups) are analysed into 10-30 identifying
   features, each with a category, a permanence (`Permanent` heat-press/manufacturing details, `SemiPermanent` creases and
   wear, `MatchSpecific` mud and stains) and a distinctiveness of 1-5. You can edit, verify or add features by hand.
2. **Scan** - every photo in the library is checked (low effort) for players in the target kit, and whether the number or
   name matches. Each player's sleeve is read as short, short over a long base layer, long or unknown; when the shirt's own
   sleeve length is known (set on the shirt page, or read from the reference photos when it is analysed), anyone in the
   other sleeve length is ruled out before comparing (a short sleeve over a base layer counts as short). Only plausible
   sightings go forward, and the comparison checks the sleeves again.
3. **Compare** - each candidate sighting is compared against every numbered feature (high effort), with the reasoning on
   angle, movement and image quality recorded per feature. The reference photos are prompt-cached across a run.
4. **Score** - `EvidenceScorer` turns findings into a verdict and a 0-100 score using fixed rules (documented in the
   class). The model never sets the score; a clear contradiction on a distinctive permanent feature excludes a photo,
   and different mud is never held against a shirt.
5. **Highlighting** - the fingerprint boxes each feature on the reference photo where it's clearest, and every comparison boxes where it checked each feature on the match photo (coordinates in thousandths of the image, so they fit any display size; answers given in pixels are discarded rather than guessed). The report draws numbered green/red boxes on each photo and has a side-by-side view that spotlights a feature on both photos.
6. **Report** - findings are grouped by event and written up with confidence, reasoning, cited image ids, caveats and
   next steps. Examiners can confirm or reject each photo; the report page prints to PDF.

## Companies and branding

Shirts, photo libraries and reports belong to a **company**, not a user. Every user belongs to one or more companies
(roles: Member, Admin, Owner) and works in one at a time (the switcher in the header). Lists show the current company;
a single item opens for any member of its company. Sign-up creates a company the new user owns; admins and owners add
existing accounts by email on the company's Members tab. Site admins manage every company from Admin > Companies.

Each company has its details, contact information, logo, primary/secondary colours, and a **report template** and
**certificate template** (`/company/:id`). The templates are JSON owned by the web app (`web/src/branding.js` holds
their shape and defaults; anything unset falls back to the default wording) and cover what's shown, fonts, colours,
headings, statements, reference/number prefixes, small print and the PDF footer, with `{company}`, `{shirt}`,
`{reportRef}`, `{certificateNumber}` and `{date}` placeholders. When a report is built, the company's brand is copied
into it, so issued documents never change; "Reload From Company" in the report builder copies it again.

## Photo libraries

A library is a folder of match photos (sub-folders are fine). Event metadata comes from, in order:
`photo.jpg.json` next to a photo, `event.json` in its folder (`{ "event": "Arsenal v Everton", "date": "2024-05-19",
"caption": "...", "credit": "..." }`), or the folder name (`2024-05-19 Arsenal v Everton`).

Getty Images: implement `GettyImagesSourceProvider` (see the notes in `Core/Sources/ImageSources.cs`). It needs an API
key and licence terms that allow automated analysis. The pipeline only needs local files plus metadata, so nothing
else changes.

## Accuracy

The verdict logic is tested, but how well the vision model reads fine detail has not been measured on real shirts yet.
Before relying on it, run it on shirts whose matches are already known (including some deliberate non-matches) and
compare the verdicts. Treat its output as a strong shortlist for an examiner, not a certificate.

## Brand

Black pitch, emerald and floodlight gold. Page `#F3F4F0`, cards white, text `#0F1C16`, muted `#5E6B64`. A near-black
header `#0A1410` with a floodlight-gold highlight `#E9B949` and a gold hairline; buttons, links and focus in emerald
`#0F7A52` with white text. Type: Space Grotesk (titles), Barlow Condensed 800 (the wordmark), Inter (UI), JetBrains Mono (references and
numbers); documents keep Barlow Condensed for headlines. The tokens are the `:root` variables at the top of
`web/src/app.sass` and `web/src/quasar-variables.sass`.

A company's colours re-theme the app at runtime (`applyAppTheme` in `web/src/branding.js`): its primary colour becomes
the accent (darkened if it wouldn't read on white) and a dark secondary colour becomes the header.

The product name and tagline live in `web/src/product.js`; change them there to rename the app. The wordmark
(`web/src/components/BrandWord.vue`) sets the name in Barlow Condensed: its O is drawn as a magnifying glass (white lens, gold handle), SIGHT is gold and its final T is a gold t-shirt;
WORN is white on dark and black on light. The mark (a shirt whose fabric
becomes a fingerprint whorl, with a focal point at its centre) is `web/src/components/WornsightMark.vue`; its `framed`
version sets it in a black tile inside gold viewfinder corners and matches the favicon, `web/public/favicon.svg`. The
code, projects and database keep the original `Wornprint` names.
