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
| **Fluid bonuses follow the pawn** | Fluid genes, blue balls and drugs work on whatever penis a pawn has, so a transplant loses only what was grown. |
| **Virile gene** | An adult carrier's balls fill up in 1 day instead of 4, and recover from overuse four times as fast. |
| **Hypervirility pill** | A drug with the same effect for 3 days. Not addictive. Made at the drug lab after researching drug production, only with the Genetic Mastery meme. |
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

The meme unlocks the gene sculpter, the *hypervirility pill*, transhumanist floors, the sleep accelerator and the neural supercharger, and gives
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
Everything the machine does is paid in **DNA**. The cum tank breaks cum down as it goes in and stores its DNA (up to 1000). The DNA is used up bit by bit while it works.
- **Cum:** 1 cum = 1 DNA. Haulers fill the tank on their own up to the target level (default 500). While the
  machine is working they only bring more once it is below 80% of the target. Change the target with
  the slider, or turn auto-refuel off.
- **A prisoner:** see [DNA extraction](#dna-extraction).

While the machine is empty, its window shows how full the tank is, measured against the target level.

DNA can't be taken out again, and what is in the tank is **lost when the machine is deconstructed or destroyed**.

**One price rule:** 10 DNA x the pawn's **genetic complexity** x **days**. Complexity counts as at least 5.

| What | Counts as | Complexity 5 or less | Complexity 12 | Complexity 20 |
|---|---|---|---|---|
| Growing a child | every day (an embryo twice as much) | 50 a day | 120 a day | 200 a day |
| Implant gene | 1 day, with the new genes counted | 50 | 120 | 200 |
| Fluid reset | 1.2 days | 60 | 144 | 240 |
| Fluid increase | 2.25 days | 112 | 270 | 450 |
| Implant xenogerm | 3 days: the pawn's germline plus the xenogerm's genes | 150 | 360 | 600 |
| Pleasure | 4 days | 200 | 480 | 800 |
| Medic | 6 days | 300 | 720 | 1200 |
| Age reversal | 8 days | 400 | 960 | 1600 |
| Bioregeneration | 25 days | 1250 | 3000 | 5000 |

- **Remove gene** is the exception: it costs as much as fabricating that gene costs in cum.
- Cycles that other mods add follow the rule too. Accelerated biosculpting and a clean room make a cycle faster, not
  cheaper.
- A **DNA rush** costs 25% of the cycle's price, or one day's DNA for a growing child.

**Big cycles are topped up as they go.** A cycle that costs more than the target level can start once the tank is filled to
that level; haulers bring the rest while it runs. If the tank runs dry, the cycle pauses until someone refills it, and
nothing is lost. A lone colonist can't haul from inside the machine: have a lifter, raise the target (up to 1000), or
stick to cycles the tank can pay for.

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
While a cycle runs, each **DNA rush** makes the rest of it **25% faster** for **25% of the cycle's price**, up to 8 rushes
(+200%: three times as fast for three times the DNA). It stacks with accelerated biosculpting and a clean room, and ends
with the cycle. The price is used up over the rest of the cycle, so keep the tank filled: a rushed cycle empties it
faster.

### DNA extraction
For a colony without enough cum. Select a colonist who follows the meme, right-click an adult **prisoner** and choose
**Extract DNA**. The colonist carries them to the nearest free gene sculpter; eight hours later the prisoner is dead and
the tank is fuller.
- **Yield:** 100 DNA, +25 per trait and +10 per point of gene complexity. What doesn't fit in the tank is lost; the
  confirmation tells you how much room there is.
- **Not while their genes are regrowing** (after a xenogerm or a gene extraction). The menu shows how long is left.
- Colonists may be upset, as when a prisoner is killed for their organs.

### Growing children and embryos
The gene sculpter also works like a vanilla growth vat, with the same buttons, but on DNA instead of nutrition. If the
tank runs dry the occupant gets biostarvation, so keep it filled.

A **DNA rush** here costs as much as the child uses in a day and adds **+25% learning**, up to 8 rushes, for as long as the child stays inside:
- faster vat learning (skill XP),
- growth points, which vanilla vats don't give. **4 rushes = full birthday choices.**

Growth speed is unchanged.

A child who can't walk in on their own is brought by a hauler. Unlike with the vanilla vat, a **lifter** can do it too.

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

- **One mechanitor**, always male (the starting drug needs a penis), with the vanilla *mad scientist* childhood and adulthood. The childhood comes with the
  **Psychopath** trait. The adulthood gives Intellectual, Shooting, Medical and Crafting, but disables hauling and
  mining: let the lifter haul. The Mechanitor start's forced Recluse trait is removed.
- **Mechanoids:** a lifter and an agrihand.
- **Research:** Electricity, Batteries, Basic Mechtech and **Xenogermination**: enough for the gene assembler and the
  gene sculpter. Unlike in the Mechanitor start, Microelectronics is left to research, and so are Gene Processor and
  Archogenetics.
- **Items:** the Mechanitor start's (900 steel, 100 plasteel, 55 components, 1000 silver, ...), plus **10 hypervirility
  pills** (30 days, at one pill every 3 days).
- **The first days** hold a few surprises.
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
| *Much fluid* / *very much fluid* gene (rjw-genes) | x3 / **x15** | always on, for any penis or vagina the pawn has |
| *Evergrowth* gene (rjw-genes) | grows the penis to max size (x2) in ~5 days, then x1.05 fluid per day | its own growth stops at **x100**, after about 94 days. Everything else multiplies on top: with very much fluid **x1500** |
| *Virile* gene or *hypervirility pill* (this mod) | blue balls (up to **x4** cum) are full after **1 day** instead of 4 | same maximum, reached more often; drained also wears off 4 times as fast. Adults only. Gene and drug together: **x7**, full in about 14 hours. More pills last longer, but aren't stronger |
| *Fluid increase* cycle (Cumpilation; gene sculpter or biosculpter pod) | **10 days of evergrowth** per cycle, permanent: **x1.63** | works with or without the evergrowth gene and shares its limit of x100, reached after 10 cycles. 2.25 days per cycle; accelerated biosculpting halves it |
| *Lecithin* (Cumpilation, drug lab) | x1.5 for ~2 days | worth it only on a producer who orgasms often |

Without evergrowth, 5 fluid increase cycles (about 11 days in the machine, half with accelerated biosculpting) grow a penis
to x11.5, and 10 cycles to the full x100. With evergrowth and very much fluid, a rested pawn reaches the limit below after
about 47 days, and after about 75 days even without rest; each fluid increase cycle takes 10 days off that, but evergrowth
stands still while the pawn is in the machine.

**The limit:** one penis makes **at most 1000 cum per orgasm**, whatever you combine and however rested the pawn is.
That fills four buckets or onahole beds. You can change or remove the limit in the settings.

**Bucket range:** a bucket catches cum from sex within 3 cells (basic) or 4 cells (advanced) in the same room,
both cum that lands outside and the spill of pawns too full to hold more. Select a bucket to see the area; the
advanced bucket also shows its 10-cell cleaning range in a second colour.

**How many buckets?** One orgasm's cum is shared between all the buckets in range, so extra buckets don't make more cum.
But each bucket or onahole bed catches **at most 250 cum per ejaculation**, so really big producers need several. What
nobody catches ends up on the floor, as far as the filth cap allows, or is lost.

**Checking the numbers:** open the info card of a penis (health tab, the **i** next to it). Genetic Mastery adds
**Fluid multiplier (part)**, what this penis has grown, **Fluid multiplier (pawn)**, what the pawn's genes, blue balls and drugs
add right now, and **Fluid multiplier (total)**, which also counts size, body size and age.

**Transplants:** what a penis has *grown* (evergrowth and fluid increase cycles) belongs to it and moves with it to a new
owner. Everything else belongs to the *pawn* and works on a new penis at once. So a transplant needs no fluid reset any
more; the new penis just starts growing from its own number.

## Mod settings
Options → Mod settings → **Genetic Mastery**. Every slider shows its default.

| Setting | Default |
|---|---|
| Fabrication: cum per point / minimum cost | 100 / 100 |
| Fabrication: archite cum multiplier | x2 |
| Fabrication: work amount | 4000 |
| Gene sculpter and hypervirility pill need the meme | on |
| Gene cycle length | 8 hours |
| DNA rush: price | x1 (25% of the cycle's price; one day's DNA for a growing child; x0 = free) |
| DNA rush: most rushes per cycle or growing child | 8 (+200%) |
| DNA per complexity point and day | 10 (0 = free) |
| Complexity counts as at least | 5 |
| A xenogerm implant counts as | 3 days |
| DNA extraction: base / per trait / per complexity point | 100 / 25 / 10 |
| Removal: cost as a share of the fabrication cost | 100% (0% = free) |
| Cum tank size | 1000 |
| Virile gene and hypervirility: blue balls and recovery speed | x4 |
| Cum balance fixes (below) | on |
| Most cum per orgasm and penis | 1000 (0 = no limit) |
| Fluid increase cycle: days of growth | 10 |
| Most cum per bucket or onahole bed from one ejaculation | 250 (0 = no limit) |
| Spill caught / cumflation over full before spilling | 75% / 0.25 |
| Max cum filth per map | 300 |

### Cum balance
Genetic Mastery runs on cum, so it fixes flaws in other mods that made one way of collecting it pay many times more
than the others, or almost nothing. Each fix patches another mod. All but the last two in this list can be turned off in
the settings, for example once that mod fixes it:
- **Full pawns spill the rest** (RJW, Cumpilation): a load inside someone fills them only up to what they can
  hold (swallowed as food only as far as they are hungry, cumflation up to a little over full, cumstuffing up to
  full); the rest spills, and 75% of it is caught by their onahole bed or a cum bucket in range. Before, everything
  over those limits was lost, so huge loads gave less inside than on the tits. Over-full receivers also only stop
  to spray for a moment now.
- **Limit per device**: one cum bucket or onahole bed catches at most 250 cum (adjustable) from one ejaculation. The rest
  flows over to the next device in range, then to the floor. Before, a single device took a load of any size.
- **Cum filth cap** (performance): no new cum filth appears on a map that already has 300 (adjustable), so heavy
  producers cannot bury the floor and slow the game. Filth already there still thickens and can be collected.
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
- **Fluid bonuses belong to the pawn** (Cumpilation, RJW Genes): fluid genes, blue balls, drained and lecithin used to be
  multiplied into the penis and divided out later. That went wrong after a transplant, a reload or a fluid reset, lagged behind
  an orgasm, and made evergrowth's limit depend on the order of the genes. Now they are added up from what the pawn has,
  whenever cum is made.
- **Fluid increase cycle** (Cumpilation): 10 days of evergrowth per cycle, up to evergrowth's x100, instead of x1.3 per cycle
  without end. Breasts still get x1.3.

## FAQ
**My gene assembler has no Bills tab.** It was built before the mod was enabled. Rebuild it.

**The pawn walked to the gene bank but nothing happened.** The genepack may have been moved or used meanwhile. Order
it again.

**I can't find the gene sculpter in the build menu.** It needs Xenogermination research, and your colony's primary
ideoligion must have the Genetic Mastery meme.

**The pawn loaded the genepack but didn't get in.** The genepack stays in the machine. Choose *Implant gene* again (it is
listed as *already loaded*), or use the **Eject genepack** button.

**Can I use it on an existing save?** Yes. Gene assemblers need rebuilding. Pawns who already had a fluid gene (*much* or *very
much fluid*), and those with blue balls, drained or lecithin at that moment, still have the old bonus in their penis and
now count it twice. One *fluid reset* cycle clears that, along with everything grown.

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
