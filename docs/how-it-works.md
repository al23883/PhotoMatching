# How it works — in plain English

This is a walk-through of what the app actually does when it checks whether a football shirt
was worn in a particular match. No technical background needed. If you can picture a police
line-up and a fingerprint, you already have the two ideas it's built on.

---

## The big idea

You own a shirt and you think it was worn by a particular player in a particular game.
Proving that means finding photos of that game and showing the shirt in the photo is the
*same physical shirt* you own — not just the same design that thousands of fans also bought.

The app does this the way a human expert would, only much faster and across far more photos:

1. It learns what makes **your** shirt unique.
2. It looks through a big library of match photos for anyone wearing that kit and number.
3. For each possible sighting, it compares the shirt in the photo against yours, detail by detail.
4. It scores how good the match is using **fixed rules**, not a gut feeling.
5. It writes you a report you can read, print, or hand to a buyer or auction house.

Each shirt-check is called a **report** (internally, a "run"). A report moves through five
stages, which you can watch happen live: **Fingerprinting → Scanning → Comparing → Reporting → Done**.

---

## Step 1 — Learn what makes your shirt unique (the "fingerprint")

Before it can find your shirt in a crowd, the app has to know what's special about it.

You upload a few clear reference photos of your shirt (front, back, close-ups). The app studies
them and builds a **fingerprint**: a numbered list of distinguishing details. For each detail it
records:

- **What it is** — e.g. exactly where the name and number sit, how the fabric's woven pattern
  lines up with the badge and sponsor, a stitching quirk, a print flaw, a repair.
- **How permanent it is** — some things never change (**permanent**), some can change over time
  (**semi-permanent**), and some only apply to one match (**match-specific**, like mud or a
  one-off patch).
- **How unusual it is** — rated 1 to 5. A detail every copy of the kit shares (it *has* a sponsor)
  scores low; a detail unique to your shirt (the number sits 3mm left of centre) scores high.
- **Where to look for it** and the best angle to see it.

The AI zooms over every part of each reference photo before writing anything, and aims for
**12 to 30 details**, favouring permanent ones. Because most match photos are taken from the front,
it must include at least **6 distinctive details you can check from the front**. The best of these
describe exactly where the faint woven pattern in the fabric falls against the sponsor's letters,
the maker's logo and the badge. That placement is effectively random for each shirt, so it works
like a fingerprint. It also records every crease, snag, mark or stain, notes whether the shirt is
short- or long-sleeved, and marks the badge, logo and sponsor so later photos can be lined up
against them. Finally, it suggests extra reference photos that would make matching more reliable.

This only happens once per shirt. If you run several reports on the same shirt, the fingerprint
is reused.

> **Why it matters:** only the *unusual, permanent* details can actually prove a match. "It has
> the right badge" is true of every shirt of that kit, so on its own it proves nothing. The
> fingerprint is what lets the app tell *your* shirt apart from every other copy.

---

## Step 2 — Point it at a photo library

You choose a **photo library** — a collection of match photographs (for example, agency photos
from a season). The app makes sure the library is up to date and counts the photos.

---

## Step 3 — Scan every photo for the right kit and number

Now the app looks at **every photo** in the library with a quick, cheap pass, asking one simple
question: *is there anyone here wearing the target team's kit and number?*

- Anyone whose **number or name clearly matches** is always kept for a closer look.
- Where the number can't be read (say, a front-on shot), up to a few players in a **plausible
  matching kit** are kept too — the detailed step can rule them out later.
- Players are ruled out early if the obvious things are wrong — for example, the shirt in the
  photo is **long-sleeved** and yours is short-sleeved. That can't be the same shirt, so there's
  no point comparing it.

For each photo the AI lists up to 6 players worth checking. For each one it says whether the kit
matches your reference photos (yes, possibly or no), whether the number or name matches (yes, no or
can't be read), and how long the sleeves are. It also boxes the shirt, badge, logo and sponsor, and
notes anything that helps identify the game: the opposition's kit, the scoreboard, advertising
boards, the weather, and whether the kit is clean (early) or muddy (late). A number that's only
partly visible counts as "can't be read", never "no", so a real sighting isn't thrown away.

The photos kept for a closer look are called **candidates**. Identical copies of the same photo
are only scanned once.

---

## Step 4 — Compare each candidate, detail by detail

This is the heart of it. For each candidate, an AI vision model (Claude) sets the shirt in the
photo **side by side** with your shirt and checks it against the fingerprint, one numbered
detail at a time.

To give it the best possible view, the app:

- Zooms into the player's shirt at full resolution (in a wide photo the shirt might only be a
  few hundred pixels across).
- **Lines the shirts up** using fixed points — the logo, badge and sponsor — so it can predict
  where each of your shirt's details *should* appear on the shirt in the photo, and zoom in on
  exactly that spot. This is what lets it compare "like with like".
- Shows a **pattern-enhanced** copy of fiddly areas, where the woven tonal pattern is amplified
  so faint fabric lines become visible.
- Shows **paired close-ups** of the same three areas (around the logo, the badge and above the
  sponsor) on both shirts, so the pattern's placement can be compared directly.

The AI first checks the sleeve length on both shirts. It then gives one finding for **every**
numbered detail: one of three results, plus how sure it is (**Low / Medium / High**):

- **Consistent** — this detail matches your shirt.
- **Inconsistent** — this detail is different.
- **Not visible** — couldn't be seen in this photo.

It only says Consistent if it actually saw the *specific* detail. "That area looks like the same
kit" isn't enough and counts as Not visible. Each finding comes with a sentence saying what it saw
and a box showing where on the photo it looked, so a person can check it. The AI also notes any
new marks (fresh mud, grass stains, tears) that help link photos from the same game, and writes a
short plain-English summary of the photo.

Importantly, the AI does **not** decide the verdict. It only reports what it sees, detail by
detail. The verdict comes next, from fixed rules.

---

## Step 5 — Score it with fixed rules (not opinion)

The app turns those per-detail findings into a **score out of 100** and a **verdict**, using
rules that are the same every time. Because the rules are fixed, every verdict can be traced
back to the exact details that caused it.

In plain terms:

- **Matching an unusual, permanent detail adds to the score.** The more unusual and the more
  certain, the more it adds.
- **A detail every shirt of the kit shares adds nothing** — it can't prove *your* shirt.
- **A clear mismatch on a permanent detail counts against it**, and a clear mismatch on a very
  distinctive permanent detail **rules the photo out completely** (it can't be the same shirt).
- **Mud, stains and one-off marks never count against a match.** They change from game to game —
  a clean shirt in one photo and a muddy one in another can still be the same shirt. (They're
  used instead to tell which photos come from the same match.)
- **Low-certainty disagreements don't count against the photo**, but they're flagged as
  "unresolved" for a person to check, and they stop a photo being called a confident match.
- **Details clustered in the same small area count once.** One close look can confirm several
  neighbouring details at once, so they aren't treated as independent pieces of evidence.

The verdict then falls into one of four buckets:

| Verdict | Roughly what it means |
|---|---|
| **Match** | Strong, high-confidence agreement on several distinctive permanent details, nothing contradicting. |
| **Probable match** | Good agreement, but not quite enough to be certain. |
| **Inconclusive** | Too little of the shirt was visible to decide either way. |
| **Not a match** | A distinctive detail is clearly wrong, the sleeve length differs, or the disagreements outweigh the agreements. |

---

## How the score is calculated (the exact logic)

For anyone who wants the precise rules, here is how the 0–100 score and the verdict are worked out.
Every number traces back to the individual details — the AI never sets the score.

**Each detail's weight**

```
weight = distinctiveness (1–5) × certainty (Low 0.4, Medium 0.7, High 1.0)
```

- A **matching** detail adds its weight to **support**, scaled by how permanent it is:
  permanent ×1.0, semi-permanent ×0.6, match-specific ×0.8.
- A **clear mismatch** adds to **contradiction**: permanent ×2.0, semi-permanent ×0.5,
  match-specific nothing (mud and stains differ between games).
- A detail every shirt of the kit shares (distinctiveness 1–2) adds **nothing**.
- A **low-certainty** mismatch isn't counted — it's flagged for a person to check.

**Patterns in the same area count once**

Details clustered close together on the shirt form one **area**. Within an area the strongest match
counts in full and the rest count **half**, and the verdict counts *areas*, not individual details —
because one close look can confirm several neighbouring details at once. Matches spread across
**different parts** of the shirt therefore count for far more than many matches in one spot.

**The score**

```
score = 100 × support ÷ (support + contradiction + 4)
```

The "+4" means a couple of weak agreements can never score highly on their own.

**The verdict, checked in this order**

- **Not a match** — the sighting couldn't be confirmed, the sleeve lengths differ, a permanent
  detail of distinctiveness 4 or 5 clearly mismatches (medium or high certainty), or contradiction
  outweighs support.
- **Match** — score ≥ 75, at least **3** distinctive permanent details agree across different areas
  (with 2+ at high certainty), and nothing distinctive is left unresolved.
- **Probable match** — score ≥ 50 and at least **2** distinctive permanent details agree.
- **Inconclusive** — anything else (usually too little was visible to decide).

Here "distinctive permanent details agree" means permanent details of distinctiveness 3 or more,
matched with medium or high certainty. A low-certainty match still adds a little to the score but
never counts towards the verdict.

**A worked example**

- Three permanent details, each distinctiveness 4, all matched with high certainty in different
  areas of the shirt. Each adds 4 to support, so support is 12 and the score is
  100 × 12 ÷ 16 = **75**. That's a **Match**.
- With only two of those details, the score is 100 × 8 ÷ 12 = 67. That's a **Probable match**.
- Add one clear (medium-certainty) mismatch on a permanent detail of distinctiveness 4 and the
  photo is **Not a match**, however much else agrees.

When a whole game is scored, the same formula runs on the pooled details from all its photos.

---

## Step 6 — Combine the photos from each game

Several photos of the same game are stronger together than any one alone. So the app **pools**
all the photos from a game and scores them as a group:

- Different photos contribute different details — one shows the number placement, another the
  pattern by the badge; together they prove more than either alone.
- The **same** detail seen in several photos is still one physical detail, so it's counted once —
  but seeing it repeatedly makes it more certain. Two medium-certainty sightings count as high,
  and two low-certainty sightings count as medium.
- **Burst shots** (near-identical frames of the same moment) count as a single look.
- Photos that clearly *don't* match — or that a human reviewer rejected — are **set aside**, not
  blended in. (Players sometimes swap shirts at half-time, so mixing in a different shirt would
  muddy genuine evidence.)

Each game ends up with its own combined verdict and score, worked out by the same rules as a
single photo.

---

## Step 7 — Write the report

Finally, an AI writes the plain-English report: a headline answer, short bullet points, a
"where your shirt was worn" summary, things worth knowing, and suggestions for making the case
stronger.

The AI only writes the **wording**. Every verdict and score in the report is the fixed-rule one
from the steps above — the write-up can't overrule the evidence.

---

## What the AI does — and what it doesn't

The AI (Claude, made by Anthropic) is used at five points. Its job is always to **look and
describe**. It has a zoom tool so it can inspect any part of a photo at full resolution.

| Stage | What the AI does |
|---|---|
| **Fingerprint** | Studies your reference photos and writes the list of identifying details, with their ratings and locations. |
| **Scan** | Looks at each library photo and lists the players who might be wearing your shirt. |
| **Pre-screen** (economy mode only) | Takes a quick look at the pattern around the logo, badge and sponsor, to drop clear non-matches. |
| **Compare** | Checks the shirt in each candidate photo against your fingerprint, one detail at a time. |
| **Report** | Writes the plain-English wording of the report. |

Everything else is done by **fixed rules in the app**, not by the AI:

- enhancing and cropping the photos, and lining the shirts up
- predicting where each detail should appear on the shirt in the photo
- ruling out sleeve-length mismatches
- skipping duplicate photos and near-identical burst shots
- every weight, score and verdict, and combining photos per game
- reusing past results and keeping to the cost cap

---

## A person stays in control

The app is a tool for an expert, not a replacement for one. On the report you can:

- **Confirm or reject** any photo. Your decision is shown on the report and feeds back into the
  combined game score.
- **Remove a detail** the AI got wrong. The photo is re-scored instantly without it.
- **Build a final report** — choose which photos and close-ups to include, rewrite any wording,
  add the shirt's history (where it was bought, previous owners, paperwork), sign it, and
  generate a polished PDF. You can also issue a separate **Certificate of Authenticity**.

Everything you change is saved automatically and never alters the original AI findings.

---

## Why you can trust the result

- **Verdicts come from fixed rules, not an AI's opinion** — the same evidence always gives the
  same verdict, and every verdict is explained.
- **Only distinctive, permanent details count** toward a match — generic kit features are ignored.
- **Changeable things (mud, stains) never count against you.**
- **Obvious impossibilities are caught** — e.g. a sleeve-length mismatch rules a photo out.
- **A clear contradiction on a standout detail rules a photo out entirely**, even if lots of
  other things match.
- **A human can always override it.**

---

## Being efficient with time and cost

- **Reuse:** if you've checked the same photos for this shirt before, those results are reused at
  no extra cost. (If the scoring rules have improved since, old results are re-scored with the
  new rules automatically.)
- **Economy mode:** a cheaper, slower path for large photo libraries. See below.
- **Cost cap:** you can set a spending limit. If a run reaches it, it stops cleanly, tells you
  what was left unchecked, and can be resumed later — finished work is reused.
- **Resumable:** if the process is interrupted, it picks up where it left off rather than starting
  over.

---

## Standard vs economy mode

Economy mode makes the cheap early stages cheaper and adds a quick filter before the expensive
comparison. The fingerprint, the detailed comparison, the scoring rules and the report are the same
in both modes.

| | Standard | Economy |
|---|---|---|
| **Scanning the library** | The most capable AI model (Claude Opus) | A much smaller, cheaper model (Claude Haiku). Libraries of 100+ photos are sent as a discounted batch, which can take minutes to hours. |
| **When comparing starts** | As soon as each candidate is found, alongside the scan | Only once every photo has been scanned |
| **Pre-screen** | None | A mid-size model (Claude Sonnet) checks the pattern around the logo, badge and sponsor, and drops candidates that are clearly a different shirt |
| **Detailed comparison** | Claude Opus, for every candidate | Claude Opus, for candidates that pass the pre-screen |
| **Lined-up close-ups of each detail** | Yes | No |
| **Fingerprint, scoring, report** | Same | Same |

Most of the saving comes from the smaller scanning model, which costs a small fraction of the
largest model.

**What economy mode gives up**

- **Lined-up close-ups.** The small scanning model doesn't mark the badge, logo and sponsor
  accurately enough to line the shirts up, so those marks are discarded. Without them the app can't
  show "this is where detail #7 should be" side by side; the AI has to find each detail itself.
- **Pre-screen mistakes.** If the pre-screen wrongly rules a photo out, that photo never gets the
  detailed comparison, so a real match could be missed. It's told to keep a photo whenever it's
  unsure, and the report shows how many were ruled out.
- **A less careful first pass.** The smaller model may misread a distant number or kit more often,
  so some real candidates may never be found.
- **Speed.** Large libraries can take hours, and nothing is compared until the whole scan is done.

Economy results are kept separate from standard ones, so a later standard run won't reuse them.

**Which to use:** economy mode for searching a large library cheaply; standard mode when accuracy
matters most, or when the library is small enough that the cost doesn't matter.

---

## What you get at the end

- A **report** you can read on screen or print, with the overall answer, a confidence score, the
  games your shirt was matched to, and the photo evidence with the matching details circled.
- An **evidence pack** — a downloadable zip with the checked photos, every finding, and the
  shirt's fingerprint, for a buyer, auction house, or independent expert to inspect.
- A **final report PDF** and optional **Certificate of Authenticity**, branded and signed.

---

## Honest limitations

- The AI can be wrong, which is exactly why a person reviews the findings and why the wording
  always recommends an independent check before you rely on it.
- It can only find what's in the photo library you give it — a shirt worn in a game with no
  photos in the library can't be matched.
- Results are only as good as the reference photos of your shirt. Clear, well-lit close-ups of
  the distinctive areas give the strongest fingerprint and the best matches.
- A low score doesn't mean your shirt wasn't worn in that game — often it just means the available
  photos don't show enough to confirm it. (This tool matches a shirt to a specific game; it doesn't
  judge whether a shirt is genuine or fake.)
