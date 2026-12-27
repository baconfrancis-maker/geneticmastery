# Genetic Mastery

*"Humanity must evolve itself to perfection."*

A RimJobWorld add-on for RimWorld **1.7**. It adds an ideoligion that treats the genome as something to be perfected,
and the tools to do it: **grow any gene from cum**, then **add it to a pawn, or take one away, in the gene
sculpter**. Cum becomes a real resource, and pawns who live on it can be bred for it.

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
| **Gene sculpter** | A new machine: biosculpter pod and growth vat in one. It needs no nutrition and binds to nobody; it runs on DNA. |
| **Implant gene** | An 8-hour cycle that **adds** a genepack's genes to a pawn, keeping the genes they already have. |
| **Implant xenogerm** | A 2-day cycle that turns a pawn into a custom xenotype. No surgeon needed, so it works for a lone colonist. |
| **Remove gene** | An 8-hour cycle that removes one gene, xenogene or germline. |
| **Cum tank** | Haulers keep it filled. What it really stores is the DNA in the cum: 1 cum = 1 DNA. |
| **DNA extraction** | Short on cum? Extract a prisoner's DNA into the tank. It kills them. |
| **DNA rush** | Pay extra DNA to speed up a running cycle, or to boost the learning of a growing child. |
| **Huge balls gene** | An adult carrier's balls swell day by day, until they make about 5 times as much cum. |
| **Cum nutrition** | Cum is tasty food, two cum digestion genes and two matching artificial stomachs. |
| **The Mad Scientist** | A Mechanitor-style scenario with everything this mod needs researched from the start. |
| **Ideoligion preset** | *Genetic masters*: a preset built on the Genetic Mastery meme. |
| **RJW Quirks support** | With RJW Quirks active, the cum digestion genes grant the Cumslut quirk. |

The vanilla biosculpter pod and growth vat are left alone. The graphics are vanilla's, apart from the two
small screens on the gene sculpter.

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

Accelerated biosculpting is a good pick, because it speeds up every gene sculpter cycle.

The meme unlocks the gene sculpter, transhumanist floors, the sleep accelerator and the neural supercharger, and gives
a techist style. Only followers of the meme can implant or remove genes and extract DNA (you can turn the meme
requirement off in the settings).

### 2. Fabricate a gene
1. Research **Xenogermination**. For archite genes you also need **Archogenetics**.
2. Select a **gene assembler**, open its **Bills** tab and add **fabricate gene** (or **fabricate archite gene**).
3. A gene picker opens, laid out like the xenotype editor. Search or browse, click a gene, and accept. Hover a gene
   to see its cost. You can change the gene later with the button under the bill.
4. A colonist with Intellectual 6+ and the Research work type brings the cum and fabricates the genepack.

**Cost:** 100 cum per point of complexity plus metabolism (metabolism counts as a positive number), at least 100.
Archite genes cost double, plus their archite capsules.

> Gene assemblers built **before** you enabled the mod don't get the Bills tab. Deconstruct and rebuild them.

### 3. Build a gene sculpter
Once **Xenogermination** is researched and your colony's primary ideoligion has the Genetic Mastery meme, the **gene
sculpter** is in the Biotech build menu. It takes 180 steel and 5 components (Construction 4) and uses 200 W while
working, 50 W idle.

It does the work of a biosculpter pod **and** a growth vat, one job at a time. It never needs nutrition and never binds
to one pawn.

### 4. Fill the cum tank
Everything the machine does is paid in **DNA**. The cum tank breaks cum down as it goes in and stores its DNA (up to 5000). The DNA is used up bit by bit while it works.
- **Cum:** 1 cum = 1 DNA. Haulers fill the tank on their own up to the target level (default 500). While the
  machine is working they only bring more once it is below 80% of the target. Raise the target with
  the slider before a big job, or turn auto-refuel off.
- **A prisoner:** see [DNA extraction](#dna-extraction).

While the machine is empty, its window shows how full the tank is, measured against the target level.

DNA can't be taken out again, and what is in the tank is **lost when the machine is deconstructed or destroyed**.

The more genes a pawn has, the more DNA they need:

| What | DNA |
|---|---|
| Gene implant | 10 per point of the pawn's **total complexity after the implant** |
| Xenogerm implant | 30 per point: the pawn's germline plus the xenogerm's genes |
| Gene removal | as much as fabricating that gene costs in cum |
| Biosculpting cycle | 10 per point of complexity, at least 50 |
| Growing a child | 10 per point of complexity **per day**, at least 50 per day |
| Growing an embryo | twice that |
| DNA rush | 100 each |

Example: a pawn at complexity 12 implanting a 3-complexity gene pays 150 DNA.

### 5. Sculpt a pawn
Select the pawn and right-click the gene sculpter, or select the machine and use its **Gene sculpting...** button. The menu
lists every cycle; the ones that can't start are greyed out with the reason.

- **Implant gene:** pick a genepack from the ground or a gene bank. The pawn fetches it and climbs in. Eight
  hours later they have its genes as xenogenes, and the genepack is used up. Unlike a xenogerm, an implant **adds** genes
  instead of replacing them, so you can keep stacking. The vanilla metabolism limit (−5) still applies.
- **Implant xenogerm:** assemble a xenogerm at the gene assembler (that is where you name the xenotype), then pick it here. The
  pawn carries it in and comes out two days later as the new xenotype, without a coma. As in vanilla, it **replaces all
  their xenogenes**, so put every gene you want to keep in the xenogerm.
- **Remove gene:** pick one of the pawn's genes. Xenogenes and germline (native) genes are both listed, each marked.
- **Biosculpting:** every cycle of the vanilla pod, including those other mods add to it, such as Cumpilation's *fluid
  increase*. Pawns who aren't adults only get the gene and healing cycles.

Pawns walk in themselves; you can't put someone else in a cycle, except a prisoner for DNA extraction. To change a
prisoner's genes, assemble a xenogerm and implant it with the vanilla surgery.

### DNA rush
While a cycle runs, each **DNA rush** costs 100 DNA and makes the rest of it **25% faster**, up to 8 rushes (+200%, three
times as fast). It stacks with accelerated biosculpting and a clean room, and ends with the cycle. The DNA the running
cycle still needs is set aside, so a rush can never starve it.

### DNA extraction
For a colony without enough cum. Select a colonist who follows the meme, right-click an adult **prisoner** and choose
**Extract DNA**. The colonist carries them to the nearest free gene sculpter; eight hours later the prisoner is dead and
the tank is fuller.
- **Yield:** 100 DNA, +25 per trait and +10 per point of gene complexity. What doesn't fit in the tank is lost.
- Colonists may be upset, as when a prisoner is killed for their organs.

### Growing children and embryos
The gene sculpter also works like a vanilla growth vat, with the same buttons, but on DNA instead of nutrition. If the
tank runs dry the occupant gets biostarvation, so keep it filled.

A **DNA rush** here costs 100 DNA and adds **+25% learning**, up to 8 rushes, for as long as the child stays inside:
- faster vat learning (skill XP),
- growth points, which vanilla vats don't give. **4 rushes = full birthday choices.**

Growth speed is unchanged.

**Backstories:** with 4+ rushes, a pawn who grows up in the machine gets the *DNA-simulated* childhood and adulthood
backstories: +8 Social in total.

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

- **One mechanitor**, always male (the starting gene needs a penis), with the vanilla *mad scientist* childhood and adulthood. The childhood comes with the
  **Psychopath** trait. The adulthood gives Intellectual, Shooting, Medical and Crafting, but disables hauling and
  mining: let the lifter haul. The Mechanitor start's forced Recluse trait is removed.
- **Mechanoids:** a lifter and an agrihand.
- **Research:** Electricity, Batteries, Basic Mechtech and **Xenogermination**: enough for the gene assembler and the
  gene sculpter. Unlike in the Mechanitor start, Microelectronics is left to research, and so are Gene Processor and
  Archogenetics.
- **Items:** the Mechanitor start's (900 steel, 100 plasteel, 55 components, 1000 silver, ...), plus a **genepack with the
  *huge balls* gene** and **50 cum**: enough to implant it, on yourself or on your first test subject.
- **Wreckage:** four pieces of your shuttle lie around the landing site. Deconstruct them for 150 steel each. After that
  you need someone, or a tunneler, who can mine.
- **A first test subject:** after one day, RJW's *wild nymph* walks in, manhunting. Down her and capture her.
- **The world dislikes you:** every faction except permanent enemies starts at **−50 goodwill**. That is still neutral,
  so traders and quests come, but it takes little to turn a faction hostile. Gifts and quests win them back. Pirates
  are unchanged.

The genetic masters ideoligion preset suits the story, but any ideoligion works. Without the Genetic Mastery meme you
can't build the gene sculpter, unless you turn that rule off in the settings. The starting-goodwill rule is also
available in the scenario editor for your own scenarios.

## Getting enough cum
Cum comes from Cumpilation's gatherers: each orgasm into one makes about 1 cum per 25 fluid. An average human makes
about 20 fluid, so **1 cum per orgasm**. That is slow, so dedicated producers pay off. Everything below multiplies
the same fluid output, so they stack:

| Source | Effect | Notes |
|---|---|---|
| *Much fluid* / *very much fluid* gene (rjw-genes) | x3 / **x15** | applied once, when the gene is added |
| *Evergrowth* gene (rjw-genes) | grows the penis to max size (x2) in ~5 days, then x1.05 fluid per day | stops boosting fluid at multiplier 100 (about 40 days with very much fluid) |
| *Huge balls* gene (this mod) | **+0.5 to the multiplier per day**, up to x5 (about 8 days) | adults only; stays with the part, also after a transplant. Fluid genes multiply on top, in any order: with very much fluid it reaches **x75** |
| *Fluid increase* cycle (Cumpilation; gene sculpter or biosculpter pod) | **x1.3 per cycle**, permanent | 2.25 days per cycle, no cap; accelerated biosculpting halves it |
| *Lecithin* (Cumpilation, drug lab) | x1.5 for ~2 days | worth it only on a producer who orgasms often |

A pawn with very much fluid reaches multiplier 100 after about 7 fluid increase cycles (roughly two weeks of pod
time, one with accelerated biosculpting): about **80 cum per orgasm**, or **160** once evergrowth has grown the penis
to maximum size. Evergrowth alone gets there in about 40 days. Pod cycles keep going past that; evergrowth doesn't.

**The limit:** one penis makes **at most 1000 cum per orgasm**, whatever you combine and however rested the pawn is.
That fills four buckets or onahole beds. You can change or remove the limit in the settings.

**Bucket range:** a bucket catches cum from sex within 3 cells (basic) or 4 cells (advanced) in the same room,
both cum that lands outside and the spill of pawns too full to hold more. Select a bucket to see the area; the
advanced bucket also shows its 10-cell cleaning range in a second colour.

**How many buckets?** One orgasm's cum is shared between all the buckets in range, so extra buckets don't make more cum.
But each bucket or onahole bed catches **at most 250 cum per ejaculation**, so really big producers need several. What
nobody catches ends up on the floor, as far as the filth cap allows, or is lost.

**Checking the numbers:** open the info card of a penis (health tab, the **i** next to it). Genetic Mastery adds
**Fluid multiplier (part)**, the part's own multiplier that all the boosts above stack on, and **Fluid multiplier
(total)**, which also counts size, body size and age. A removed penis shows its part multiplier too.

**Transplants:** the part multiplier belongs to the penis, so every boost moves with it to a new owner, including
the fluid gene bonus. A new penis doesn't get the bonus of fluid genes the pawn already has. To fix that, run
Cumpilation's ***fluid reset*** cycle after the transplant: it sets the new penis to x1 and applies the pawn's fluid genes
again. Huge balls and evergrowth then grow it from there, day by day. The reset also wipes growth and fluid increase
cycles from every other part, so do it before you start building up.

## Mod settings
Options → Mod settings → **Genetic Mastery**. Every slider shows its default.

| Setting | Default |
|---|---|
| Fabrication: cum per point / minimum cost | 100 / 100 |
| Fabrication: archite cum multiplier | x2 |
| Fabrication: work amount | 4000 |
| Gene sculpter needs the meme | on |
| Gene cycle length | 8 hours |
| DNA rush: DNA per rush (+25% each) | 100 (0 = free) |
| DNA rush: most rushes per cycle or growing child | 8 (+200%) |
| Implant and biosculpting: DNA per complexity point | 10 (0 = free implants) |
| Biosculpting: least DNA per cycle | 50 |
| Growth: DNA per complexity point per day | 10 (0 = free) |
| DNA extraction: base / per trait / per complexity point | 100 / 25 / 10 |
| Xenogerm implant: price compared with a gene implant | x3 |
| Removal: cost as a share of the fabrication cost | 100% (0% = free) |
| Cum tank size | 5000 |
| Huge balls gene: growth per day / maximum | +0.5 / x5 |
| Cum balance fixes (below) | all on |
| Most cum per orgasm and penis | 1000 (0 = no limit) |
| Most cum per bucket or onahole bed from one ejaculation | 250 (0 = no limit) |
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
- **Limit per device**: one cum bucket or onahole bed catches at most 250 cum (adjustable) from one ejaculation. The rest
  flows over to the next device in range, then to the floor. Before, a single device took a load of any size.
- **Cum filth cap** (performance): no new cum filth appears on a map that already has 300 (adjustable), so heavy
  producers cannot bury the floor and slow the game. Filth already there still thickens and can be collected.
- **Blue balls and drained update on orgasm** (Cumpilation): the cum amount used to change about 33 seconds after
  an orgasm, so a quick second orgasm still got the full blue balls bonus. Now it changes at once.
- **Fluid reset keeps active genes** (Cumpilation, RJW Genes): the cycle used to wipe the bonus of fluid genes the pawn
  still has, and of blue balls and lecithin. Now it applies them again, also on a transplanted penis.
- **Fluid genes take their bonus back** (RJW Genes): after reloading a save, removing *much fluid* or *very much fluid* left
  the bonus behind, and adding the gene again multiplied it a second time. Now it is remembered in the save.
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

**I can't find the gene sculpter in the build menu.** It needs Xenogermination research, and your colony's primary
ideoligion must have the Genetic Mastery meme.

**The pawn loaded the genepack but didn't get in.** The genepack stays in the machine. Choose *Implant gene* again (it is
listed as *already loaded*), or use the **Eject genepack** button.

**Can I use it on an existing save?** Yes. Gene assemblers need rebuilding.

**I'm updating from a version that used the biosculpter pod and growth vat.** Before you update, let running gene cycles
finish, eject loaded genepacks and xenogerms, and eject the cum from pod and vat tanks: whatever is still inside is lost.
Pawns still in one of the old cycles are let out when the save loads.

## Credits and license
- **Nutritious Cum** by **sugg** (https://gitgud.io/nazeeeem/nutritious-cum): the cum digestion genes, the stomachs
  and "nutrition while cumstuffed" are based on that mod's features and numbers. They're reimplemented here for
  RimWorld 1.7 with new code; no code or art was copied. Thanks to sugg for the original idea and design.
- Built on RimJobWorld, Cumpilation, rjw-genes and RJW Quirks, whose mechanics this mod uses and explains.

**License:** MIT (see [LICENSE](LICENSE)): anyone may use, change and redistribute this mod, including its logo, as
long as the copyright notice is kept. This covers only this mod's own files. RimWorld's textures, which the mod uses
by path, are not included and stay Ludeon's. The mods it depends on keep their own licenses (Cumpilation:
AGPL-3.0; RJW and RJW Quirks: MIT); none of their code or files are included here.
