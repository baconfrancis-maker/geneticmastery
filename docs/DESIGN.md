# Genetic Mastery: design

> *Humanity must evolve itself to perfection.*

A new way to manipulate pawns' xenogenes: DNA is extracted from cum (an RJW/Cumpilation resource), fabricated
into a chosen gene, and applied or removed in the gene sculpter. The mod also comes with its own meme.

Status per section: **[spec]** = the author's requirement, **[plan]** = proposed implementation, **[open]** = needs a decision.

---

## 1. Meme: Genetic Mastery [spec]

Modelled on vanilla **Transhumanist** (`Data/Ideology/Defs/MemeDefs/Memes_Misc.xml`), but focused on the self rather than on technology.

Description, along the lines of: *"Humanity must evolve itself to perfection."*

**Keeps from Transhumanist**
- Required precepts (via `requireOne`, so they can't be changed):
  - Biosculpting: Accelerated (`Biosculpting_Accelerated`)
  - Age reversal: Demanded (`AgeReversal_Demanded`)
  - Eating nutrient paste: Don't mind (`NutrientPasteEating_DontMind`)
  - Body modification: Approved (`BodyMod_Approved`). This can't be changed to disapprove.
- Buildable via `addDesignators` and `addDesignatorGroups`: hex tile (`Tile_Transhumanist`), hex carpet
  (`Floor_Transhumanist_Carpet` group), neural supercharger, sleep accelerator.
- Style: Techist (`thingStyleCategories`).
- Agreeable trait: Body modder (`Transhumanist`). Disagreeable: Body purist (`BodyPurist`).

**Differs from Transhumanist**: it does *not* have
- Sleep accelerator: Preferred
- Neural supercharge: Preferred
- Slicecap: Relaxed (the `selectOneOrNone` apparel pair)
- Research specialist role

**Incompatible with Transhumanist.**
- [plan] Use the exclusion tag `FleshAugmentation`. Vanilla shares this tag between Transhumanist and Flesh Purity, so
  we also become incompatible with Flesh Purity, which fits the theme.
- [plan] Write our own symbol packs and generalRules text, about evolution and genes rather than machines.

## 2. Gene fabricator (was: DNA synthesiser): a new building [spec] - BUILT (step 3), awaiting in-game test

- Takes cum, extracts its DNA, and produces a **gene of choice**. Archite genes are possible.
- Cost: **gene complexity × 100 cum**. Archite genes also cost their vanilla archite capsules (`biostatArc`), to keep the game balanced.
- [plan] Cum item is `Cumpilation_Cum` (stack 250, $0.10 each). Cumpilation becomes a dependency.
- [plan] A work-bill style UI: pick a gene, pawn hauls cum (+ capsules), works, and the building produces the gene item.
- [plan] Tunable in mod settings: cum per complexity (default 100), minimum cost for complexity ≤ 0 genes.

## 3. Gene sculpter [spec] - BUILT (2026-12-26), awaiting in-game test

Replaces the integration into the vanilla biosculpter pod and growth vat, which cluttered both (author, after playing).
The vanilla buildings are untouched again.

- **One building**, biosculpter pod + growth vat, one job at a time. No biotuning, no nutrition.
- **Unlock:** Xenogermination research, and the colony's primary ideoligion has the meme (same setting as the cycles).
- **Price:** 180 steel, 5 components. A pod and a vat together cost 270 and 8; the author wanted less steel at the start.
- **Cum tank** (named "DNA tank" at first; the author wanted the old name back): 1 cum = 1 DNA, holds 1000 (author, 2026-12-27; was 5000), default target 500 (author; was 300). It holds DNA, not cum: nothing comes back out, and it is lost
  with the building (author).
- **Pay as you go (author, 2026-12-27):** the cost is fixed when the pawn enters and taken evenly over the cycle. A cycle can
  cost more than the tank holds: it starts once the tank is at its target level (or holds the whole price), haulers top it
  up, and it pauses while the tank is empty. Nothing is lost by a pause.
- **One price rule (author, 2026-12-27):** 10 DNA x complexity (at least 5) x days. No maximum: a machine without a
  complexity limit needs a price without one.
  - growth: per day, embryos twice that. An empty tank means biostarvation, as in vanilla.
  - implant gene: 1 day, on the complexity after the implant. Implant xenogerm: 3 days, on germline + xenogerm.
  - every other cycle: its normal length. Accelerated biosculpting makes it faster, not cheaper.
  - exception: removing a gene costs the fabrication cost of that gene, the mirror of making it.
  - Before: a flat 10 x complexity for any biosculpting cycle, so bioregeneration (25 days) cost the same as medic (6).
- **DNA extraction (author):** the way in for colonies without cum. A prisoner dies for 100 DNA + 25 per trait + 10 per
  complexity point. Prisoners only, adults only, confirmed first; colonists react as to organ harvesting.
  Not while their genes are regrowing: new genes have to manifest first (author, 2026-12-27).
- **DNA rush:** the former cum rush: +25%, at most 8. Cycle speed, or learning for a growing child. Costs 25% of the cycle's
  price, so all 8 give three times the speed for three times the DNA (author, 2026-12-27; was 100 flat); for a child one day's
  DNA. Its price joins what the cycle still owes. Extraction rushes are paid at once, or an empty tank could never be filled.
- **Vanilla's cycles are all there**, other mods' included. Minors only get gene work and healing.
- **Dropped (author):** putting other pawns into cycles (a xenogerm by vanilla surgery is enough for prisoners).
- **Xenogerm cycle:** dropped at first ("just one gene at a time"), back on 2026-12-26 (author): vanilla needs a second pawn
  for the surgery, so the lone scientist could never get a custom xenotype. Replaces all xenogenes, as in vanilla. 2 days,
  no coma, and 3 x the implant price per point, so gene implants keep their use.
- **Look:** the vanilla pod, handle and all, with the growth vat's glass over its window. When idle, the window
  shows the cum tank's level as white fluid, relative to the **target level** (author, picked from four drafts). Full and
  glowing while an adult is in a cycle, red during a DNA extraction, clear glass while growing someone.
- **Screens:** a static terminal and a slow pulse monitor on the two white panels (author, after drafts with a helix and
  with the mod's icon: neither says much about a machine). The pulse is calm while empty, a little quicker with someone
  inside, red during a DNA extraction, and both are dark without power. Our own art, the first in a building.
- **Menu:** right-clicking lists every cycle directly, *Implant gene* and *Remove gene* first (author).
- **Refilling:** up to the target while idle (author); vanilla's 80% rule only while it works.

## 4. Nutritious Cum, absorbed [spec] - DONE (step 2)

Credited in About.xml and README.md: Nutritious Cum by sugg, https://gitgud.io/nazeeeem/nutritious-cum.

Bring the features of the outdated Nutritious Cum mod into this mod, including the quirk fix that is already done
(`GeneticMastery.Quirks`).

Features to carry over, from its README:
- Cumslut stomach: a prosthetic. Cum gives more food, other food gives less, and the pawn gets food over time while stuffed.
- Cum digestion stomach: a weaker version with no penalty, plus food over time while stuffed.
- Hyper cum digestion gene: same effect as the cumslut stomach, and gives the Cumslut quirk.
- Cum digestion gene: same effect as the cum digestion stomach, and gives the Cumslut quirk.

[open] **Licensing:** nutritious-cum has no LICENSE file, which means all rights are reserved. Its code and
textures can't be copied into a mod that may be published unless the author gives permission. The features themselves
can be reimplemented independently, with our own code, defNames and art. Its code is only about 214 lines.

## 5. Build order [plan]

1. Meme. XML only, and it can be tested on its own.
2. Nutritious Cum features, reimplemented. Small, and it brings in the Cumpilation dependency early.
3. Gene fabricator (was: DNA synthesiser) and the gene item.
4. Gene apply/remove cycles (first in the biosculpter pod, now in the gene sculpter). These carry the most C#.
5. Balancing pass: mod settings, research gating.

## 6. Open questions
Decided 2026-12-08:
- **Gene pool:** any gene in the game can be fabricated. Cost is the only limit.
- **Fabricator output:** a vanilla 1-gene **genepack**, so it also works with the vanilla gene bank and assembler.
- **Nutritious Cum:** **reimplement** with our own code, defNames and textures. Placeholders until art exists.
- **Exclusions:** incompatible with **both** Transhumanist and Flesh Purity (vanilla tag `FleshAugmentation`).
- Meme defName `GM_GeneticMastery`. Its icon is the vanilla xenogerm texture, which the author preferred over generated art.

- Nutritious Cum reimplemented with the same numbers. Additions: the two genes are mutually exclusive
  (`exclusionTags`), and the cumslut stomach installs like a vanilla prosthetic.

- **Gene fabrication (step 3)**: first a separate "gene fabricator" building (earlier "DNA synthesiser"). On 2026-12-08 the
  author chose to reuse the **vanilla gene assembler** instead: it gets a Bills tab next to its xenogerm assembly,
  worked under the Research work type. Research follows the vanilla branch: *fabricate gene* needs Xenogermination, and *fabricate archite gene* needs
  Archogenetics (Xenogermination -> Gene processor -> Archogenetics). Adding a bill opens a gene picker laid out
  like the xenotype editor (card grid, collapsible categories, search). The cost is max(100, (complexity + |metabolism|) x 100) cum, doubled for archite genes (2026-12-09),
  set by the author on 2026-12-08. Work 4000, Intellectual 6. Output is one vanilla genepack.

- **Art (2026-12-08):** only the mod logo (`About/Preview.png`) and the mod-list icon (`About/ModIcon.png`,
  made by `Tools/IconTool/make_mod_icon.py`) are custom (since 2026-12-26 also the gene sculpter's
  two screens). Everything else reuses vanilla graphics,
  which suits the author. The icon is the logo itself, simplified for ~24 px: drip cut off so it fills more of
  the square, small details smoothed away, white sticker edge (author, 2026-12-16). Hand-drawn look-alikes
  (2026-12-15/16) were rejected: they didn't look good next to the logo.

- **2026-12-26: the gene sculpter (section 3) replaces the pod and vat integration.** The next three entries are history:
  their prices, rush numbers and picker flow carried over, the buildings, "putting others in", the xenogerm cycle and
  the forced-biosculpting memory did not. The mad scientist scenario no longer starts with Biosculpting, Growth Vats, Gene Processor
  or Microelectronics (author).

- **Biosculpter gene cycles (step 4, decided 2026-12-08):** two cycles on the vanilla pod, 8 hours each
  (pod speed rules apply, so Biosculpting: Accelerated is faster). No research: only pawns whose ideoligion has the
  Genetic Mastery meme may use them.
  - *Gene implant:* adds the genes of a loaded genepack as xenogenes, next to the existing ones (a xenogerm
    replaces them instead). The genepack is used up. Keeps the vanilla metabolism limit (total metabolism >= -5).
    Costs 10 cum x the pawn's total complexity after the implant (all active genes, endogenes too; metabolism not
    counted; at least 10), so heavily modified pawns pay more (author, 2026-12-09; lowered from 100 after testing,
    then to 10 on 2026-12-15).
  - *Gene removal:* removes one chosen xenogene or germline gene (germline genes allowed from 2026-12-20, at the author's
    request; before, never endogenes). Costs as much cum as fabricating that gene (decided 2026-12-09; was a flat 100).
    Paid from the cum tank.
  - **Two steps (2026-12-09):** fabricate the genepack, then right-click the pod with the pawn and pick a genepack
    (from the ground or a gene bank) or a xenogene. The pawn fetches what is needed and climbs in.
  - **Cum tank (2026-12-09):** both cycles take their cum from a tank on the pod (the vanilla refuel mechanic:
    haulers fill it, target-level slider, auto-refuel toggle, eject). Holds 5000 (complexity 500 at 10 per
    point), default target 300 (author, 2026-12-09). Paid when the pawn enters. Pod nutrition was
    rejected: vanilla turns it into one number, needs only ~5 nutrition and shares it with every cycle.
  - **Cum rush (2026-12-15):** our cycles went from 1 to 8 hours, and while **any** cycle runs (vanilla ones too)
    the pod offers "cum rush: 1 hour" and "cum rush: finish" buttons that pay 100 cum per hour skipped (pro rata,
    rounded up) from the tank. Waiting or paying is the player's choice (author). Counted in cycle time, before the
    pod's own speed factors. Only offered while the colony's primary ideoligion has the meme (same setting as the
    cycles' meme requirement); the occupant's own ideoligion doesn't matter, so the colony can rush anyone.
  - **Cum rush as a speed multiplier (2026-12-16, author):** replaces the 1 hour / finish buttons. One button: each
    rush pays 100 cum and adds +25% cycle speed for the rest of the current cycle, up to 8 rushes (+200%). It
    multiplies the pod's own speed factor (accelerated biosculpting, biotuning, cleanliness), applied as a postfix on
    `CycleSpeedFactor`. Resets when the cycle ends.
  - **Milky white glow (2026-12-15):** our gene cycles, Cumpilation's fluid increase cycle (was yellow) and any
    cycle once it has been rushed make the pod glow milky white, as if the occupant were bathing in cum (author).
  - **No complexity cap** for the pod: overdoing genes is part of the fun (author, 2026-12-09). Cost balances it.
  - **Putting others in (2026-12-20, author):** right-click a prisoner, a slave (rebellious ones too), a downed
    colonist or a downed wild pawn with a pawn selected: one "Biosculpt..." entry opens a second menu with every cycle (one entry per cycle
    made the pawn's menu too long; changed 2026-12-20, author); the selected pawn
    carries them in. Colonists who aren't downed walk in themselves, as before. The pod is the one tuned to the
    pawn, else the nearest free one (vanilla's rule). The **meme counts for the carrier**, not the occupant
    (prisoners rarely share it). Prisoners, slaves and wild pawns get a bad memory on entering ("forced into a
    biosculpter pod", -5 mood, 6 days, stacks to 3 at half effect); downed colonists don't (it's care). Our gene
    cycles open their picker first ("Gene implant (genepack)..."); the carrier fetches the item, loads
    it and carries the pawn in. Replaces vanilla's "Carry X to biosculpter (Y cycle)" entries, which were long and
    stopped at the first cycle they couldn't start. Menu labels shortened at the same time: the pod's own menu says
    "Gene implant (genepack)...", "Xenogerm implant...", "Gene removal...", and drops vanilla's duplicate
    "Cannot start ... cycle" lines for them.

- **Growth vat cum rush (2026-12-16, author):** the growth vat gets a cum tank, smaller than the pod's (1000, default
  target 400), and the same cum rush button (100 cum per +25%, at most 8), to make up for vanilla vat learning.
  The in-game explanation is in `GM_RushVatDesc`. It boosts **learning only**, not growth speed: vat learning (skill
  XP) fills faster by the bonus, and the pawn earns growth points at bonus x the outside rate with a full learning
  need (vanilla vat pawns earn none). Four rushes = full birthday choices. The bonus lasts until the pawn leaves the
  vat (there is no cycle to reset with). Same meme rule as the pod.
- **DNA-simulated backstories (2026-12-16, author):** 4+ rushes before 13 (the amount that gives full birthday
  choices) replace vanilla's "vatgrown child" + "colonist" with our childhood "DNA-simulated child" and adulthood
  "DNA-simulated adult" (short "simulant"). Each gives +4 Social and nothing else (the Sex skill bonus was
  dropped 2026-12-26); the rest the pawn has to learn. RJW's "Vat-Grown Sex Slave" was not used (it also
  disables Intellectual). Given at 13 like vanilla's vat-grown childhood, and only when vanilla picked that one
  (over ~20 days of aging in a vat).
- **Public wording (2026-12-16, author):** the README keeps the growth section short and mechanical; the flavour
  text stays in game only.

- **Mad Scientist start (2026-12-26 and 27, author):** 1000 cum was a strange thing to bring. For a day it was a genepack
  with our own gene and 50 cum to implant it; now it is 10 doses of *hypervirility*, 30 days of the same effect, and no cum. Steel: the scientist can't mine, so
  shuttle wreckage gives 150 a piece. It falls from the sky in two events, 3 pieces after 2 days and 3 after 3 days (first 4 pieces
  at the start); the nymph comes after 1 day, so every early day brings something.
  These events are secret: hidden on the scenario page, not hinted at in the intro and not described in the README. A starting tunneler was rejected as too much; wanting one is the goal.
  The scientist is always male (author): a woman can't use the drug or make cum.
  No airwire headset either (author), unlike the Mechanitor start.

- **Virile (2026-12-27, author):** first "rising yield", then "huge balls", which raised cum production up to x5. Production is
  heavily modified by other mods already and reaches the 1000 cap without us, so the gene now works on the recharge: blue
  balls and drained run 4 times as fast. More cum over time, the same maximum per orgasm. Sex drive is not raised directly,
  but fuller blue balls raise it through Cumpilation (up to x1.7), which suits the gene. Metabolism 0 instead of -1.
  In the reproduction category with its own icon (a refilling drop): the vanilla fertile icon suggested fertility, which it
  has nothing to do with. Combining it with sterile is allowed on purpose.
- **Hypervirility (2026-12-27, author):** a drug with exactly the gene's effect for 3 days, modelled on Cumpilation's lecithin:
  same ingredients, not addictive, small overdose risk. A second dose adds 3 days, not strength. Gene and drug do add up (author): x7, full in about 14 hours, for a very active
  producer who also needs the sex drive to use it. Only followers of Genetic Mastery can make it (author, for the story);
  the meme setting covers that too. It is a secret (author): nobody buys or sells it, and it isn't in random loot.
  Named "hypervirility pill" since 2026-12-28 and listed under drug production (author), still behind the meme.
- **Fluid bonuses belong to the pawn, growth to the penis (2026-12-27, author):** much/very much fluid, blue balls, drained and
  lecithin are worked out live and never written on the part. A new penis gets them at once; an old one keeps only what
  evergrowth and fluid increase grew. "So it just works", without a fluid reset. This replaces four fixes: fluid genes after a
  reload, evergrowth's order, blue balls lagging behind an orgasm, and the improved fluid reset. No support for old saves (author).
- **Fluid increase = 10 days of evergrowth (2026-12-27, author):** x1.63 per cycle for a penis, limit x100 shared with evergrowth,
  for every pawn, with or without the gene. Fairer than x1.3 without end: a shortcut, not a second source. Our machine refuses the cycle when
  there is nothing left to grow.
- **Cum output (2026-12-26, author):** combining genes, cycles and drugs is meant to pay off: a very well combined producer
  should make 400-1600 on genes alone, depending on rest. So the fluid genes keep their strength and price, and the result is capped: **1000 cum per orgasm and penis** (a setting),
  the catch of three buckets and an onahole bed.

- **Mod settings (step 5, 2026-12-09):** sliders for fabrication cum per point (100), minimum cost (100), archite
  multiplier (x2), fabrication work (4000), meme requirement (on), cycle length (8 h), most rushes (8), removal cost as a share of the fabrication cost (100%) and, since 2026-12-26, extraction (100 / 25 / 10).
  Since 2026-12-27: DNA per complexity point and day (10), minimum complexity (5), xenogerm days (3), rush price (x1), tank
  size (1000), fluid increase days (10). Defaults = the balance above.
- **Fluid stats (2026-12-15):** a sex part's info card shows its part and total fluid multipliers, so players can
  see what their producers make (author). Since
  2026-12-27 also the pawn's own share.
- **Research (2026-12-08):** the meme grants no research. Gene fabrication needs the normal research (author's choice).

- **Cum balance (2026-12-19):** collection in other mods was badly lopsided: a titjob next to several cum buckets
  paid each bucket the whole orgasm, vaginal sex lost most of a big producer's load to the overflow spray, anal and
  oral pay nothing, the onahole bed collector spilled, and the living cumbucket gene never emptied. The author's
  rule: **fix outright flaws in other mods, keep their design decisions**, keep the fixes in this mod, say which
  mod each one patches, and be ready to remove it when upstream fixes it. Step 1, done: the five flaws (bucket
  split, overflow capture, mutual masturbation, onahole partner bed and whole-orgasm catch, living cumbucket drain
  and double fill), each with a settings toggle (docs/TECHNICAL.md, "Cum balance"). Step 2 (2026-12-20): **fill to
  capacity, spill the rest**, the same rule for every way in: oral swallows only what the food need has room for,
  cumflation fills to 1.0 + 0.25 (a short overflow, which the author wanted to keep briefly), stuffing to 1.0; the
  rest spills at **75%** into the receiver's onahole bed, else buckets in range, else the floor. No cap on what
  buckets catch, until 2026-12-26: **at most 250 cum per device and ejaculation** (a setting), the rest flows over to the
  other devices and then the floor, because one device swallowed loads of any size (author). Slow movement while cumflated stays (a gene counters it). Buckets show their catch and cleaning
  ranges. Performance (2026-12-20): a cap on cum filth per map (300, a setting; earlier versions could lag from too much filth), and the bucket search scans around the pawn instead of the whole room. Blue balls / drained now change the cum amount at the orgasm, not up to 33 s later (the author noticed the card lag; the lag also let a quick second orgasm keep the x4). Still open: deflate multipliers, the living cumbucket's 50 cum per severity, this mod's own costs.
