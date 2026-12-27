# veriworn

**Seen. Matched. Proven.** Photo-matches a physical football shirt against match photography to work out which match(es) it was worn in, and
writes a report explaining, feature by feature, why each photo does or doesn't match.

## Projects

The layout follows Finzite's: flat projects at the root, models in Core, data access in Data, all logic in Services, and one
project per outside provider.

| Folder | What |
|---|---|
| `Veriworn.Core` | `Models/` (entities), `Enum/` and `Helpers/`. Depends on no other project |
| `Veriworn.Data` | EF Core `VeriwornDbContext`, migrations, `DbInitializer` (first-start data). Depends on Core |
| `Veriworn.Services` | All business logic. Services at the root with their `Interfaces/`; requests and responses in `Models/<Area>/`; `Investigations/` (fingerprint, library indexer, investigation runner), `Matching/` and `Grading/` (the fixed rules), `Vision/` (prompts, schemas, results), `Imaging/`, `Storage/`, `Sources/`, `Helpers/`. Depends on Data |
| `Veriworn.Claude` | The Claude client (`IClaudeVisionClient`), the only project that uses the Anthropic SDK |
| `Veriworn.Getty` | Getty Images as a photo source (stub) |
| `Veriworn.Mws` | The mws.com shirt-size spider (`ISpiderJob`) |
| `Veriworn.API` | ASP.NET Core API (port 5090). Controllers only translate HTTP to service calls; `Extensions/` registers everything; `Workers/` runs investigations; serves the built web app from `wwwroot` |
| `Veriworn.App` | Vue 3 + Quasar web app (dev server on 5174, proxies `/api` to 5090): `pages`, `layouts`, `components`, `router`, `services`, `stores`, `composables`, `constants`, `utils`, `css` |
| `Veriworn.SizeScraper` | Console app that runs the shirt-size spider and exports what it found as CSV (see [Player shirt sizes](#player-shirt-sizes)) |
| `Veriworn.Tests` | Unit tests |

The provider projects (Claude, Getty, Mws) depend on Services and implement its interfaces; the API registers them.

## Setup

1. The Claude API key is set per company, not in configuration: after signing in, a Company Admin opens
   the company's **Settings > AI** and pastes the key. It is stored encrypted on the company (ASP.NET Core Data Protection)
   and every AI request for that company's shirts and reports uses it.
2. SQL Server on `localhost`, database `Wornprint` (development only: the server's is `Veriworn`). Migrations are applied automatically when the API starts.
3. The frontend is built into the API's `wwwroot` by every run in Visual Studio and every Debug build, when it has changed (needs Node.js).
   For `-c Release` on the command line, add `-p:BuildWebPages=true`, or run `npm install && npm run build` in `Veriworn.App`.
4. Run `Veriworn.API` (Visual Studio, or `dotnet run -c Release --project Veriworn.API`) and open http://localhost:5090.
   For frontend work run `npm run dev` in `Veriworn.App` and use http://localhost:5174.

New migration: `dotnet ef migrations add <Name> --project Veriworn.Data --startup-project Veriworn.API`

## Releasing to the server

The server is Windows Server with IIS and SQL Server Express. Scripts are in `deploy/`.

1. **Once, on a new server:** run `Setup-IIS.ps1` there (PowerShell as administrator). It creates the IIS site and
   `appsettings.Local.json`, which points the site at the `Veriworn` database. After the database is restored, run it
   again with `-GrantSql`. For a new install with nothing to restore, use `-CreateDatabase` instead.
2. **Each release, on your PC:** `.\deploy\New-Release.ps1`. It builds the web app, runs the tests, publishes the
   API for 64-bit Windows and builds the database updater, then writes `release\Veriworn-<date>-<commit>.zip`.
3. **On the server:** unzip it and run `Install-Release.ps1` (as administrator). It backs up the database, takes the
   site offline, applies the missing migrations and one-off scripts, copies in the new files (keeping
   `appsettings.Local.json` and `App_Data`) and brings the site back. Add `-Preview` to see what it would do first.

**HTTP Error 500.30** means the site stopped while starting. The reason is in Event Viewer > Windows Logs > Application,
under `.NET Runtime`. "CREATE DATABASE permission denied" means the site couldn't open the database named in that error:
if the name is wrong, run `Setup-IIS.ps1 -Database Veriworn`; if it is right, restore it and run `Setup-IIS.ps1 -GrantSql`.
`appsettings.Local.json` is read last, so it overrides every other setting, including environment variables.

One-off SQL changes that aren't migrations go in `deploy/sql` (see the README there). The EF tool version is pinned
in `dotnet-tools.json`.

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
   class). The model never sets the score; a clear contradiction on a distinctive permanent feature excludes a photo
   (in a game with a matching photo it is taken to be another shirt the player wore, and never counts against this one;
   a shirt only fails on its photos when 2 or more from the declared game don't fit and no photo matches),
   and different mud is never held against a shirt.
5. **Highlighting** - the fingerprint boxes each feature on the reference photo where it's clearest, and every comparison boxes where it checked each feature on the match photo (coordinates in thousandths of the image, so they fit any display size; answers given in pixels are discarded rather than guessed). The report draws numbered green/red boxes on each photo and has a side-by-side view that spotlights a feature on both photos.
6. **Report** - findings are grouped by event and written up with confidence, reasoning, cited image ids, caveats and
   next steps. Examiners can confirm or reject each photo; the report page prints to PDF.

## Companies and branding

Shirts, photo libraries and reports belong to a **company**, not a user. Every user belongs to one or more companies
with a role in each (see below). Signing in opens the dashboard (`/`) with every company they belong to.

The company is part of every address: pages are `/{company}/shirts/68`, the API is `/api/c/{company}/shirts/68`, and its
name there (`Company.Slug`) is the only thing that says which company a request is for. `CompanyAccessAttribute` checks it
on every request, then services filter on `ICurrentCompany.Id`. A company you aren't in, one that doesn't exist, and an
item of another company all give the same 404. A controller for something a company owns derives from
`CompanyBaseController` (a test checks this). Site admins can open every company. There is no public sign-up: site admins
create accounts in Admin > Users, joining a company or starting a new one. On a new, empty database the sign-in page opens a
one-time setup page (`/setup`) instead, which creates the first account as the admin. Company Admins add
existing accounts by email on the company's Members tab, and set each member's role there. Site admins manage every company from Admin > Companies.

| Role | Where | What they can do |
| --- | --- | --- |
| Admin | Every company | Everything: open any company, change anything in it, create companies, delete empty ones, and use Administration (site-wide, not per company) |
| Company Admin | Their company | Use its shirts, photo libraries and reports; change its details, logo and colours, app style, report and certificate templates, AI key and members; read the AI log |
| User | Their company | Use its shirts, photo libraries and reports; see its settings but not change them |

"Site admin" in the code and below means Admin. A company always keeps at least one Company Admin. The API checks the role on
every change (`CompanyMapper.CanManage`); the web app only hides what a role can't use.

Each company has its details, contact information, logo, primary/secondary colours, and a **report template** and
**certificate template** (`/{company}/settings`). The templates are JSON owned by the web app (`Veriworn.App/src/utils/branding.js` holds
their shape and defaults; anything unset falls back to the default wording) and cover what's shown, fonts, colours,
headings, statements, reference/number prefixes, small print and the PDF footer, with `{company}`, `{shirt}`,
`{reportRef}`, `{certificateNumber}` and `{date}` placeholders. When a report is built, the company's brand is copied
into it, so issued documents never change; "Reload From Company" in the report builder copies it again.

## Photo libraries

A library is either a set of photos uploaded in the browser or a linked folder of match photos (sub-folders are fine).
A linked folder is only where photos are copied from: indexing copies each new or changed photo into the database, and
runs and reports use those copies. Event metadata comes from, in order:
`photo.jpg.json` next to a photo, `event.json` in its folder (`{ "event": "Arsenal v Everton", "date": "2024-05-19",
"caption": "...", "credit": "..." }`), or the folder name (`2024-05-19 Arsenal v Everton`).

Getty Images: implement `GettyImagesSourceProvider` (see the notes in `Veriworn.Getty/GettyImagesSourceProvider.cs`). It
needs an API key and licence terms that allow automated analysis. The indexer copies whatever a provider lists into the
database, so nothing else changes.

## Files

Every file lives in the database, nothing on disk: shirt photos, shirt documents (provenance letters, signed statements,
auction records), match photos, company logos and signatures. Each is a `StoredFile` row (kind, company, shirt or
library, uploader, name, type, size, SHA-256) with its bytes in `StoredFileContents`, so listing files never loads them.
A person's uploads for a shirt are tied to the shirt's company as well as to them; only a person's own signatures have
no company.

- `Veriworn.Services/Storage/FileStore` is the only code that reads or writes those tables. A stored file never changes: an edited
  photo is stored as a new file, so its hash doubles as the ETag.
- `Veriworn.Services/FileService` (`IFileService`) is the one service files are sent back through, with access
  checks. `GET /api/c/{company}/files/{id}` opens the company's files; `/api/c/{company}/shirts/{id}/documents` lists, uploads, describes and
  deletes a shirt's documents.
- The image pipeline reads through `DbFileContentReader` (cached, 512 MB).

Upgrading from a version that kept photos on disk: the first start copies everything under `App_Data` into the
database (`LegacyFileImporter`, between migrations `MoveFilesIntoDatabase` and `DropFilePaths`). Once it has started,
`App_Data` can be deleted.

## Player shirt sizes

A spider collects the shirt sizes players wore from the **football shirts** on mws.com (formerly matchwornshirt.com):
player, size, team, competition, stage, season, game and date. It lives under **Admin > Data** and in the console app
`Veriworn.SizeScraper`; both run `SizeSpider` in `Veriworn.Mws`.

- **Where the data lives.** Teams (clubs and national teams), countries and competitions are **dropdown values**
  (`Lookups`): clubs and countries in the Clubs & Countries list, competitions in the Competitions list, with a club's or
  competition's country in `Lookups.CountryId`. Players (`Players`), sources (`DataSources`), the size records
  (`PlayerShirtSizes`), the spider's runs (`ScrapeRuns`) and its page queue (`ScrapePages`) have their own tables.
  Players, teams, competitions and countries are created as they turn up, matched on their name ignoring case, accents
  and extra spaces ("Luka Modrić" = "luka modric").
- **What it reads.** The product pages listed in the site's English product sitemaps (`sitemap-products-live.xml` and
  `sitemap-products-archive.xml`). Each page's embedded data gives the product type, the player (from the product name),
  and Size, Team, Match, Stage, League and Season, plus the fixture date. Only products whose type is a football shirt
  are kept; anything else (rugby shirts, bikes, experiences) and shirts with no size are marked skipped.
- **Picks up where it left off.** The page queue is the checkpoint: every page is pending, done, skipped or failed.
  Stopping (or a crash, or the API restarting) loses nothing; the next run carries on at the next pending page. Each run
  re-reads the sitemaps and queues new pages, pages whose sitemap date has changed, and pages that failed.
- **No duplicates.** A record is keyed on the site's product id (`SourceKey`), so reading a page again, or restarting
  from scratch, updates the record in place. "Restart from scratch" queues every page again.
- **Admin > Data.** Start (or resume) the spider, stop it, restart it from scratch, and set an optional page limit. It
  shows progress over the whole queue, the latest run's counts, why it stopped, the last error and a live log. Below that:
  sizes, players, sources, runs and pages, searched and paged on the server; click a player, team, competition, source
  or run to see its records. **Export CSV** downloads every record matching the search and filters. The spider runs in
  the background of the API, one run at a time (across the API and the console app).

### How the spider behaves

- Reads robots.txt first and never requests a URL it disallows; a Crawl-delay there raises the wait.
- One request at a time, with a random wait of 45 seconds to 2 minutes between requests (configurable, never under 3 in the
  console app). The full site takes a long time (about 1,000 pages a day); that's intended.
- One fixed, honest User-Agent (`VeriwornSizeBot/1.0 ...`). No rotating user agents, no browser disguise, no proxies,
  no cookies.
- On 429 or 503 it waits the Retry-After time, or 2, 4, then 8 minutes, and after three in a row stops with status
  Blocked. On 401/403 or a bot-challenge page it stops at once as Blocked and records why. It never tries to get past a
  block or a CAPTCHA. Other server errors are retried twice after a pause; after 10 failed pages in a row the run stops.
- Settings live in the `SizeSpider` configuration section (`BaseUrl`, `UserAgent`, `MinDelaySeconds`,
  `MaxDelaySeconds`, `MaxPages`, `MaxRateLimitRetries`, `MaxConsecutiveFailures`).

**mws.com's terms.** The site's terms and conditions (clause 5.2(h)) forbid automated access beyond the interfaces it
authorises, and clause 22 claims rights in its data. robots.txt allows product pages. Running the spider is a decision
for whoever runs it.

Console app (the database must already be migrated: start the API once, or run `dotnet ef database update`):

```powershell
dotnet run --project Veriworn.SizeScraper
dotnet run --project Veriworn.SizeScraper -- --max-pages 20
dotnet run --project Veriworn.SizeScraper -- --from-scratch
dotnet run --project Veriworn.SizeScraper -- --export sizes.csv
```

Ctrl+C stops after the request in flight. The connection string comes from `--connection`, the
`ConnectionStrings__Default` environment variable, or the app's `appsettings.json`.

## Audit log

Administration > Audit Log lists what people have done: signing in, moving through a shirt's setup, analysing, grading, issuing
reports and certificates, and every other change. Each entry has the company, user, date and time, and what came of it; its
details window adds the developer information (request, status, timing, any error). The IP address is the one that reached the
server: behind a proxy or load balancer that is the proxy's, unless forwarded headers are set up.

- `[Audit(...)]` on a controller action records it (`Veriworn.API/Filters/AuditAttribute.cs`). A new action that changes something
  needs one: `AuditCoverageTests` fails without it. `KeepRequest` also keeps the request body, so never set it on a request with a
  password, key or signature in it.
- Steps opened and documents downloaded happen only in the browser, so the web app reports them (`services/activity.js`). The
  first download of a version's certificate is logged as the COA being issued.
- Page views: each page a signed-in person opens is recorded (`router/pageViews.js`), without anything after the "?". Moving
  between tabs or a shirt's setup steps isn't another page (steps have entries of their own). "Hide Page Views" leaves them out.
- The same thing done again within 10 minutes, with nothing else in between, counts on the same entry (pages save as you type).
- Entries are never changed otherwise or deleted, and outlive the shirts, companies and accounts they name.

## Security

- **Who sees what**: every shirt, photo, result and report belongs to a company, and the server checks the company and the
  role on every request (see Companies and branding). `IsolationTests` and `SiteProtectionTests` sign in as ordinary users
  and try other companies' and Administration's addresses.
- **`Veriworn.API/Security`**: the content policy and other security headers, refusing changes sent from other sites,
  request size limits, and limits on how often someone can sign in, look up a report or use the site.
- **Photos** are checked by content, not name, and refused over 50 MB or 120 million pixels. Spreadsheet exports can't carry
  formulas, and links in reports can only be http or https.
- **HTTPS**: secure cookies and the move from http to https only work once the site has an HTTPS address, so give it one
  before opening it to the internet.

## Tests

`dotnet test Veriworn.Tests` tests the server. In `Veriworn.App`, `npm test` tests the web app and `npm run test:coverage`
also measures how much of it the tests reach. Neither needs a database or calls Claude, and both run on every push.

## Accuracy

The verdict logic is tested, but how well the vision model reads fine detail has not been measured on real shirts yet.
Before relying on it, run it on shirts whose matches are already known (including some deliberate non-matches) and
compare the verdicts. Treat its output as a strong shortlist for an examiner, not a certificate.

## Brand

Page `#F4F7F5`, cards white, text `#0F1C16`, muted `#5E6B64`. The header is the logo's deep green `#0E2A24`; buttons, chips,
links, icons and focus all use `#0B7A46`, with white text on fills. The brighter tick green `#12B76A` is only in the logo itself
(and on report covers for a company with no colours). Gold (`--wp-gold`) is kept for grades and amber (`--wp-warn`) for warnings. Type: Figtree (UI and titles), JetBrains Mono (references and
numbers); documents keep Barlow Condensed for headlines. The tokens are the `:root` variables at the top of
`Veriworn.App/src/css/app.sass` and `Veriworn.App/src/css/quasar-variables.sass`.

Inside a company the pages take that company's own colours and logo (`Veriworn.App/src/utils/appTheme.js`), as do its reports and certificates
(`Veriworn.App/src/utils/branding.js`). The dashboard, profile, sign-in and administration wear veriworn's greens. Each company also
chooses its button, stepper and menu style in Settings > App Style (`Veriworn.App/src/utils/appStyle.js` and `css/company-style.css`).

The product name and tagline live in `Veriworn.App/src/constants/product.js`; change them there to rename the app. The logo artwork
is in `Veriworn.App/src/assets/brand`, used as supplied: `BrandLogo.vue` shows the full logo and `BrandMark.vue` the shirt on its own, in
two colours or plain white or black (`brandTone` in `branding.js` picks the one that reads on a background). The browser icons are
in `Veriworn.App/public`. The
development database is still called `Wornprint` (the server's is `Veriworn`), and so are the two names that stored Claude API keys are encrypted under (`SetApplicationName`
and the purpose in `ClaudeKeys`): changing either would make the saved keys unreadable.
