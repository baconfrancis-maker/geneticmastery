# Genetic Mastery: design

> *Humanity must evolve itself to perfection.*

A new way to manipulate pawns' xenogenes: DNA is extracted from cum (an RJW/Cumpilation resource), fabricated
into a chosen gene, and applied or removed quickly in the biosculpter pod. The mod also comes with its own meme.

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

## 3. Biosculpter pod: gene cycles [spec]

- **Apply gene** cycle: applies a gene of choice almost instantly. Default 1 hour, following the pod's normal rules,
  so speed-ups such as *Biosculpting: Accelerated* still apply.
- **Remove gene** cycle: removes a gene. Cost is complexity × 100 cum.
- [plan] New `CompProperties_BiosculpterPod_Cycle` subclasses, patched onto the vanilla `BiosculpterPod` ThingDef.
  The tricky part: vanilla cycles take no parameters, so we need a "choose gene" step when the cycle is selected.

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
4. Biosculpter apply/remove cycles. These carry the most C#.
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
  drawn by `Tools/IconTool/make_mod_icon.py`, 2026-12-15) are custom. Everything else reuses vanilla graphics,
  which suits the author.

- **Biosculpter gene cycles (step 4, decided 2026-12-08):** two cycles on the vanilla pod, 8 hours each
  (pod speed rules apply, so Biosculpting: Accelerated is faster). No research: only pawns whose ideoligion has the
  Genetic Mastery meme may use them.
  - *Gene implant:* adds the genes of a loaded genepack as xenogenes, next to the existing ones (a xenogerm
    replaces them instead). The genepack is used up. Keeps the vanilla metabolism limit (total metabolism >= -5).
    Costs 10 cum x the pawn's total complexity after the implant (all active genes, endogenes too; metabolism not
    counted; at least 10), so heavily modified pawns pay more (author, 2026-12-09; lowered from 100 after testing,
    then to 10 on 2026-12-15).
  - *Gene removal:* removes one chosen xenogene (never endogenes). Costs as much cum as fabricating that gene
    (decided 2026-12-09; was a flat 100). Paid from the cum tank.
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
  - **No complexity cap** for the pod: overdoing genes is part of the fun (author, 2026-12-09). Cost balances it.

- **Mod settings (step 5, 2026-12-09):** sliders for fabrication cum per point (100), minimum cost (100), archite
  multiplier (x2), fabrication work (4000), meme requirement (on), cycle length (8 h), cum rush per hour (100), implant cum per complexity
  point (10), removal cost as a share of the fabrication cost (100%) and tank size (5000). Defaults = the balance above.
- **Research (2026-12-08):** the meme grants no research. Gene fabrication needs the normal research (author's choice).