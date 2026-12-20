# Genetic Mastery

*"Humanity must evolve itself to perfection."*

A RimJobWorld add-on for RimWorld **1.7**. It adds an ideoligion that treats the genome as something to be perfected,
and the tools to do it: **grow any gene from cum**, then **add it to a pawn, or take one away, in the biosculpter
pod**. Cum becomes a real resource, and pawns who live on it can be bred for it.

- [What it adds](#what-it-adds)
- [Requirements](#requirements)
- [How to play](#how-to-play)
- [Scenario: The Mad Scientist](#scenario-the-mad-scientist)
- [Getting enough cum](#getting-enough-cum)
- [Mod settings](#mod-settings)
- [FAQ](#faq)
- [Credits and license](#credits-and-license)

Modders and the curious: see [docs/TECHNICAL.md](docs/TECHNICAL.md) for how it works inside, and
[docs/DESIGN.md](docs/DESIGN.md) for the design decisions.

## What it adds

| | |
|---|---|
| **Genetic Mastery meme** | A transhumanist-style meme built around perfecting the body through genes. |
| **Gene fabrication** | The vanilla gene assembler gets a Bills tab: turn cum into a genepack holding **any single gene**. |
| **Gene implant cycle** | An 8-hour biosculpter cycle that **adds** a genepack's genes to a pawn, keeping the genes they already have. |
| **Gene removal cycle** | An 8-hour biosculpter cycle that removes one gene, xenogene or germline. |
| **Xenogerm implant cycle** | Implant a xenogerm in the biosculpter pod: no surgeon, no coma. |
| **Cum tank** | Every biosculpter pod and growth vat gets a tank that haulers keep filled with cum. |
| **Cum rush** | Pay cum to speed up any biosculpter cycle, or to boost learning in a growth vat. |
| **Cum nutrition** | Cum is tasty food, two cum digestion genes and two matching artificial stomachs. |
| **The Mad Scientist** | A Mechanitor-style scenario with everything this mod needs researched from the start. |
| **Ideoligion preset** | *Genetic masters*: a preset built on the Genetic Mastery meme. |
| **RJW Quirks support** | With RJW Quirks active, the cum digestion genes grant the Cumslut quirk. |

No new buildings: everything uses the vanilla gene assembler, biosculpter pod and growth vat, and vanilla graphics.

## Requirements
- RimWorld 1.7 with **Ideology** and **Biotech**
- [Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077)
- [RimJobWorld](https://gitgud.io/Ed86/rjw)
- [Cumpilation](https://github.com/vegapnk/Cumpilation): provides the cum item and the ways to collect it
- Optional: RJW Quirks, rjw-genes (great together, see [Getting enough cum](#getting-enough-cum))

Load it after the mods above. It **replaces Nutritious Cum**: don't use both.

**Installing:** put the `GeneticMastery` folder (this repository) into `RimWorld/Mods/` and enable it.

## How to play

### 1. Adopt the meme
When you create or reform your ideoligion, pick the **Genetic Mastery** meme, or start from the **genetic masters**
preset (under Preset ideoligions, Strong), which has it already. It can't be combined with
Transhumanist or Flesh Purity, and it requires one of these precepts:
- accelerated biosculpting
- demanded age reversal
- approved body modification
- not minding nutrient paste

Accelerated biosculpting is a good pick, because it speeds up every pod cycle.

The meme also unlocks transhumanist floors, the sleep accelerator and the neural supercharger, and gives a techist
style. Only followers of the meme can use the gene cycles (you can turn this off in the settings). When a pawn puts
someone else in the pod, the one doing it must follow the meme.

### 2. Fabricate a gene
1. Research **Xenogermination**. For archite genes you also need **Archogenetics**.
2. Select a **gene assembler**, open its **Bills** tab and add **fabricate gene** (or **fabricate archite gene**).
3. A gene picker opens, laid out like the xenotype editor. Search or browse, click a gene, and accept. Hover a gene
   to see its cost. You can change the gene later with the button under the bill.
4. A colonist with Intellectual 6+ and the Research work type brings the cum and fabricates the genepack.

**Cost:** 100 cum per point of complexity plus metabolism (metabolism counts as a positive number), at least 100.
Archite genes cost double, plus their archite capsules.

> Gene assemblers built **before** you enabled the mod don't get the Bills tab. Deconstruct and rebuild them.

### 3. Fill the cum tank
Every biosculpter pod now has a **cum tank** (up to 5000). Haulers fill it on their own up to the target level shown
in the pod's info panel (default 300). Raise the target with the slider before big implants, turn auto-refuel off
to stop it, or eject the cum to get it back.

### 4. Implant a gene
1. Make sure the pod has nutrition loaded and is empty.
2. Select the pawn, right-click the pod and choose **Gene implant (genepack)…**
3. Pick a genepack. Genepacks on the ground and in gene banks are listed with their cost for this pawn. Ones that
   would add nothing, break the metabolism limit or cost more than the tank holds are greyed out with the reason.
4. The pawn fetches the genepack (taking it out of the gene bank if needed), loads it and climbs in. Eight hours later
   they have the new genes as xenogenes, and the genepack is used up.

**Cost:** 10 cum per point of the pawn's **total complexity after the implant**, counting all their genes. The more
a pawn has been modified, the more each new gene costs. Example: a pawn at complexity 12 implanting a
3-complexity gene pays 150 cum.

Unlike a xenogerm, an implant **adds** genes instead of replacing the pawn's xenogenes, so you can keep stacking.
The vanilla metabolism limit (−5) still applies.

**In a hurry?** While **any** biosculpter cycle runs (vanilla ones too, like age reversal or regeneration), the pod
shows a **Cum rush** button. Each rush costs 100 cum from the pod's cum tank and makes the rest of the cycle **25%
faster**, up to 8 rushes (+200%, three times as fast). The bonus stacks with the pod's own speed bonuses
(accelerated biosculpting, biotuning, cleanliness) and lasts until the cycle ends. Without a rush the cycle simply takes
its full time. The button only shows while your colony's primary ideoligion has the Genetic Mastery meme. A rushed
cycle makes the pod glow milky white, like the gene cycles and Cumpilation's fluid increase.

### Growth vat: learning boost
Every growth vat gets a tank (up to 1000) and a **Cum rush** button. Each rush costs 100 and adds **+25% learning**,
up to 8 rushes:
- faster vat learning (skill XP),
- growth points, which vanilla vats don't give. **4 rushes = full birthday choices.**

Growth speed is unchanged. The bonus lasts while the pawn stays in the vat.

**Backstories:** with 4+ rushes, a pawn who grows up in the vat gets the *DNA-simulated* childhood and adulthood
backstories: +8 Social in total, and +8 Sex with RJW Sexperience.

### Xenogerm implant (no surgeon needed)
A vanilla xenogerm normally needs a surgery by another pawn, followed by a 1–3 day xenogermination coma. In the pod,
a pawn can do it alone:
1. Make sure a biosculpter pod has nutrition loaded and is empty.
2. Select the pawn, right-click the xenogerm and choose **Implant … in a biosculpter pod**. (Or right-click the pod
   and choose **Xenogerm implant…**)
3. Confirm. Like the surgery, it **replaces** the pawn's xenotype and all their xenogenes, including ones added with
   gene implants. The confirmation lists what is lost and the new metabolism.
4. The pawn carries the xenogerm to the nearest free pod and climbs in. The cycle takes **2 days**, there's no coma
   afterwards, and it costs nothing beyond the xenogerm.

The pod's speed rules apply: accelerated biosculpting halves it to 1 day, and biotuning, a clean room and cum rushes
shorten it further.

### 5. Remove a gene
Select the pawn, right-click the pod and choose **Gene removal…**, then pick one of their genes:
xenogenes and germline (native) genes are both listed, each marked. It costs as much cum as fabricating that gene, from the tank.

### Prisoners, slaves and downed pawns
Select a pawn, right-click a **prisoner**, **slave**, **downed colonist** or **downed wild pawn** and pick
**Biosculpt...**, then the cycle. Every pod cycle is listed (ones that can't start are greyed out with the reason). The selected pawn
carries them to the pod tuned to them, or else the nearest free pod. For the gene cycles you pick the genepack,
xenogerm or gene first; the selected pawn fetches it, then carries the pawn in.
- The pawn doing the carrying must follow the Genetic Mastery meme for the gene cycles; the one going in doesn't.
- Prisoners, slaves and wild pawns put in a pod get a bad memory: *forced into a biosculpter pod* (−5 mood, 6 days).
- Colonists who aren't downed walk in themselves, from the pod's menu.

### Cum as food
- Pawns treat cum as tasty raw food.
- **Cum digestion** gene: cum gives 250% nutrition, and being cumstuffed slowly feeds the pawn.
- **Hyper cum digestion** gene: cum gives 500% nutrition, all other food only 20%.
- The **cum digestion stomach** (bionic) and **cumslut stomach** (prosthetic) give the same effects to pawns without
  the genes.
- With RJW Quirks, both genes grant the **Cumslut** quirk.

## Scenario: The Mad Scientist
A variant of Biotech's *The Mechanitor* start. You were tried as an enemy of the people for your "inhumane" work, and
escaped to a new world with two mechanoids.

- **One mechanitor** with the vanilla *mad scientist* childhood and adulthood. The childhood comes with the
  **Psychopath** trait. The adulthood gives Intellectual, Shooting, Medical and Crafting, but disables hauling and
  mining: let the lifter haul. The Mechanitor start's forced Recluse trait is removed.
- **Mechanoids:** a lifter and an agrihand.
- **Research:** the Mechanitor start's (Microelectronics, Basic Mechtech, Batteries), plus **Biosculpting,
  Xenogermination, Gene Processor and Growth Vats**. Archogenetics is left to research.
- **Items:** the Mechanitor start's (900 steel, 100 plasteel, 55 components, 1000 silver, ...) plus **1000 cum**.
- **A first test subject:** after one day, RJW's *wild nymph* walks in, manhunting. Down her and capture her.
- **The world dislikes you:** every faction except permanent enemies starts at **−50 goodwill**. That is still neutral,
  so traders and quests come, but it takes little to turn a faction hostile. Gifts and quests win them back. Pirates
  are unchanged.

The genetic masters ideoligion preset suits the story, but any ideoligion works. The starting-goodwill rule is also
available in the scenario editor for your own scenarios.

## Getting enough cum
Cum comes from Cumpilation's gatherers: each orgasm into one makes about 1 cum per 25 fluid. An average human makes
about 20 fluid, so **1 cum per orgasm**. That is slow, so dedicated producers pay off. Everything below multiplies
the same fluid output, so they stack:

| Source | Effect | Notes |
|---|---|---|
| *Much fluid* / *very much fluid* gene (rjw-genes) | x3 / **x15** | applied once, when the gene is added |
| *Evergrowth* gene (rjw-genes) | grows the penis to max size (x2) in ~5 days, then x1.05 fluid per day | stops boosting fluid at multiplier 100 (about 40 days with very much fluid) |
| *Fluid increase* biosculpter cycle (Cumpilation) | **x1.3 per cycle**, permanent | 2.25 days per cycle, no cap; accelerated biosculpting halves it |
| *Lecithin* (Cumpilation, drug lab) | x1.5 for ~2 days | worth it only on a producer who orgasms often |

A pawn with very much fluid reaches multiplier 100 after about 7 fluid increase cycles (roughly two weeks of pod
time, one with accelerated biosculpting): about **80 cum per orgasm**, or **160** once evergrowth has grown the penis
to maximum size. Evergrowth alone gets there in about 40 days. Pod cycles keep going past that; evergrowth doesn't.

**Bucket range:** a bucket catches cum from sex within 3 cells (basic) or 4 cells (advanced) in the same room,
both cum that lands outside and the spill of pawns too full to hold more. Select a bucket to see the area; the
advanced bucket also shows its 10-cell cleaning range in a second colour.

**More buckets don't mean more cum:** one orgasm's cum is shared between all the buckets in range (see *Cum
balance* below).

**Checking the numbers:** open the info card of a penis (health tab, the **i** next to it). Genetic Mastery adds
**Fluid multiplier (part)**, the part's own multiplier that all the boosts above stack on, and **Fluid multiplier
(total)**, which also counts size, body size and age. A removed penis shows its part multiplier too.

**Transplants:** the part multiplier belongs to the penis, so every boost moves with it to a new owner, including
the fluid gene bonus. The donor's replacement penis doesn't get that bonus, and if the gene is removed later the
division hits the replacement. Cumpilation's *fluid reset* cycle sets every part back to its base multiplier and
doesn't reapply gene bonuses: remove the gene, reset, then implant the gene again.

## Mod settings
Options → Mod settings → **Genetic Mastery**. Every slider shows its default.

| Setting | Default |
|---|---|
| Fabrication: cum per point / minimum cost | 100 / 100 |
| Fabrication: archite cum multiplier | x2 |
| Fabrication: work amount | 4000 |
| Gene cycles and cum rush need the meme | on |
| Gene cycle length | 8 hours |
| Xenogerm implant length | 2 days |
| Cum rush: cum per rush (+25% each) | 100 (0 = free) |
| Cum rush: most rushes per cycle or vat child | 8 (+200%) |
| Implant: cum per complexity point | 10 (0 = free) |
| Removal: cost as a share of the fabrication cost | 100% (0% = free) |
| Cum tank size: biosculpter pod / growth vat | 5000 / 1000 |
| Cum balance fixes (below) | all on |
| Spill caught / cumflation over full before spilling | 75% / 0.25 |
| Max cum filth per map | 300 |

### Cum balance
Genetic Mastery runs on cum, so it fixes flaws in other mods that made one way of collecting it pay many times more
than the others, or almost nothing. Each fix patches another mod and can be turned off in the settings, for example
once that mod fixes it:
- **Full pawns spill the rest** (RJW, Cumpilation): a load inside someone fills them only up to what they can
  hold (swallowed as food only as far as they are hungry, cumflation up to a little over full, cumstuffing up to
  full); the rest spills, and 75% of it is caught by their onahole bed or a cum bucket in range. Before, everything
  over those limits was lost, so huge loads gave less inside than on the tits. Over-full receivers also only stop
  to spray for a moment now.
- **Cum filth cap** (performance): no new cum filth appears on a map that already has 300 (adjustable), so heavy
  producers cannot bury the floor and slow the game. Filth already there still thickens and can be collected.
- **Blue balls and drained update on orgasm** (Cumpilation): the cum amount used to change about 33 seconds after
  an orgasm, so a quick second orgasm still got the full blue balls bonus. Now it changes at once.
- **Cum buckets share one orgasm** (Cumpilation): every bucket in range used to get the whole orgasm, so more
  buckets meant more cum. Now it is made once and shared.
- **Overflowing cumflation is collected** (Cumpilation): the excess a pawn sprays out over full cumflation was
  worth a fraction of leaking it and landed on the floor. Now it is worth the same as leaking and goes into the
  pawn's onahole bed collector or a cum bucket in range.
- **Mutual masturbation fills cum buckets** (Cumpilation), like handjobs already did.
- **Onahole bed collector** (RJW Onahole Extension): it also catches the cum of whoever is having sex with the
  bound pawn, not only of a pawn standing next to the bed, and catches the whole orgasm when it is not inside
  anyone and no cum bucket is in range.
- **Living cumbucket gene** (RJW Genes): it now empties as it produces (a rounding bug kept it full for weeks) and
  only fills from the partner who came.

## FAQ
**My gene assembler has no Bills tab.** It was built before the mod was enabled. Rebuild it.

**The pawn walked to the gene bank but nothing happened.** The genepack may have been moved or used meanwhile. Order
it again.

**The pawn loaded the genepack but didn't get in.** The genepack stays in the pod. Use the vanilla gene implant cycle
option on the pod, or the **Eject genepack** button.

**Why does the pod show a cum tank even for colonists who don't follow the meme?** The tank belongs to the pod.
It sits unused unless someone runs a gene cycle.

**Can I use it on an existing save?** Yes. Existing biosculpter pods get the tank and cycles, growth vats the tank
and cum rush. Gene assemblers need
rebuilding.

## Credits and license
- **Nutritious Cum** by **sugg** (https://gitgud.io/nazeeeem/nutritious-cum): the cum digestion genes, the stomachs
  and "nutrition while cumstuffed" are based on that mod's features and numbers. They're reimplemented here for
  RimWorld 1.7 with new code; no code or art was copied. Thanks to sugg for the original idea and design.
- Built on RimJobWorld, Cumpilation, rjw-genes and RJW Quirks, whose mechanics this mod uses and explains.

**License:** MIT (see [LICENSE](LICENSE)): anyone may use, change and redistribute this mod, including its logo, as
long as the copyright notice is kept. This covers only this mod's own files. RimWorld's textures, which the mod uses
by path, are not included and stay Ludeon's. The mods it depends on keep their own licenses (Cumpilation:
AGPL-3.0; RJW and RJW Quirks: MIT); none of their code or files are included here.
