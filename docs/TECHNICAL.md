# Genetic Mastery: technical notes

For modders, patchers and anyone curious how it works. The player guide is the [README](../README.md);
design decisions and their history are in [DESIGN.md](DESIGN.md).

## Layout
```
About/About.xml              mod metadata (packageId baconfrancis.geneticmastery)
LoadFolders.xml              1.7 only; optional integrations load via IfModActive
1.7/                         always loaded: Defs/, Patches/, Assemblies/ (core DLL)
1.7/Mods/RJWQuirks/          loaded only with rjw.quirks active (quirk integration DLL + patch)
1.7/Mods/Onahole/            loaded only with rim.job.world.onahole.ext active (cum balance fix 3)
1.7/Mods/RJWGenes/           loaded only with vegapnk.rjw.genes active (cum balance fixes 4 and 8)
Languages/English/Keyed/     all UI text (GM_* keys)
Source/GeneticMastery/       core C# project
Source/GeneticMastery.Quirks/  RJW Quirks integration project
Source/GeneticMastery.Onahole/ RJW Onahole Extension integration project (cum balance)
Source/GeneticMastery.RJWGenes/ RJW Genes integration project (cum balance)
Source/Directory.Build.props shared 1.7 build settings
Tools/ApiDump/               lists real 1.7 game API from metadata (types, members, signatures, private ones too)
Tools/IconTool/              icon helpers: background removal/crop/resize (logo), make_mod_icon.py (ModIcon.png from the logo), make_sculpter_screens.py, make_virile_icon.py
docs/                        DESIGN.md (decisions), TECHNICAL.md (this file)
```

## Building
```bash
cd Source/GeneticMastery && dotnet build -c Release          # core
cd Source/GeneticMastery.Quirks && dotnet build -c Release   # rjw-quirks integration
cd Source/GeneticMastery.Onahole && dotnet build -c Release  # onahole extension integration
cd Source/GeneticMastery.RJWGenes && dotnet build -c Release # rjw-genes integration
```
Each project writes its DLL straight into the matching `1.7/.../Assemblies/` folder.
If the game is somewhere else, add `-p:RimWorldDir=D:\path\to\RimWorld\`.
Builds are deterministic and path-mapped (`PathMap`), so no local paths end up in the DLLs.

### Notes on 1.7
- 1.7 runs on **.NET 10 (CoreCLR)**: target `net10.0`. Game references are `Assembly-CSharp.dll`, `UnityStubs.dll`
  and `Waylith.dll` in the RimWorld root. Harmony comes from workshop item 2009463077 `/1.7/`.
- Most RJW mods still ship net472 DLLs from their `1.6/` folders, and they load fine on 1.7. Referencing them works
  (the core project references `rjw/1.6/Assemblies/RJW.dll`, a hard dependency),
  as long as our code doesn't touch members whose signatures use Unity types.
- The 1.7 API differs from 1.6 in places, e.g. `Pawn_GeneTracker.Notify_GenesChanged` is now private. Check with
  `cd Tools/ApiDump && dotnet run -- "../../../../Assembly-CSharp.dll" "<typeRegex>" "<memberRegex>"`.
- `MayRequire` on a patch operation does not stop the game from resolving the operation's class.
  `PatchOperationFindMod` matches mod *names*, not packageIds.

## Harmony
Core: `new Harmony("baconfrancis.geneticmastery")` in `HarmonyInit` (`Nutrition.cs`): `PatchAllUncategorized()`, then
each cum balance category one by one (see [Cum balance](#cum-balance-fixes-to-other-mods)).
Quirks: `baconfrancis.geneticmastery.quirks` (`GeneticMastery.Quirks/HarmonyPatches.cs`).
Onahole: `baconfrancis.geneticmastery.onahole`; RJW Genes: `baconfrancis.geneticmastery.rjwgenes` (cum balance only).

The table lists patches on the game and RJW. Patches on other mods' code are listed under Cum balance.
The biosculpter patches act only on `CompGeneSculpterPod` (vanilla's methods aren't virtual), except the old-save one.

| Target | Kind | Why |
|---|---|---|
| `FoodUtility.NutritionForEater` | postfix | cum / non-cum nutrition factors |
| `BillUtility.MakeNewBill` | postfix | swap in `Bill_FabricateGene`, open the gene picker |
| `CompBiosculpterPod.CannotUseNowReason`, `CanAcceptOnceCycleChosen` | postfix | gene sculpter (GS): "in use for growth" |
| `CompBiosculpterPod.CannotUseNowPawnCycleReason(Pawn, Pawn, Cycle, bool)` | postfix | GS: our cycles' rules, nothing left to grow for fluid increase, and whether the tank has enough to start |
| `CompBiosculpterPod.TryAcceptPawn(Pawn, Cycle)` | prefix + postfix | GS: price before, start the drain on success |
| `CompBiosculpterPod.EjectContents` | postfix | GS: forget the unpaid DNA, ready again |
| `CompBiosculpterPod.SetBiotuned` | prefix | GS: never biotuned |
| `CompBiosculpterPod.CycleSpeedFactor` (getter) | postfix | GS: DNA rush, x(1 + 0.25 x rushes) |
| `CompBiosculpterPod.ColorizeEffecter` (private, by name) | prefix | GS: white glow (ready light too), milky for adults, red for DNA extraction |
| `CompRefuelable.ShouldAutoRefuelNow` (getter) | postfix | GS: haulers top up to the full target while idle (vanilla waits for 80%) |
| `CompBiosculpterPod.PostSpawnSetup` | postfix | vanilla pods in old saves: lets out pawns in our removed `gm_*` cycles |
| `MapPawns.PlayerEjectablePodHolder` (private, by name) | postfix | GS: finds a child on the growth side when counting who is on the map |
| `HumanEmbryo.BestAvailableGrowthVat` (private, by name) | postfix | an embryo's insert button also finds a GS when no vat is free |
| `LifeStageWorker_HumanlikeAdult.Notify_LifeStageStarted` | postfix | DNA-simulated backstories at 13 |
| `rjw.HediffComp_SexPart.GetFluidMultiplier` | postfix | the pawn's fluid bonuses (`PawnFluid`), then the cap per orgasm (`OutputCap`) |
| `rjw.HediffComp_SexPart.SpecialDisplayStats` | postfix | fluid multiplier rows in a sex part's info card |
| `Hediff.SpecialDisplayStats` (only for `rjw.Hediff_ArtificialSexPart`) | postfix | artificial parts are vanilla `Hediff_AddedPart`, which never asks its comps for rows: adds the part rows (RJW's and ours) the way `HediffWithCompDesc` does for natural parts |
| `rjw.CompThingBodyPart.SpecialDisplayStats` | postfix | part fluid multiplier on a removed part |
| `PawnBioAndNameGenerator.GiveAppropriateBioAndNameTo` | postfix | vanilla bug: a 25% pre-made (solid) character skips a pawn kind's fixed backstories; put them back, re-roll the other slot (`FixedBackstories.cs`) |
| `Pawn_GeneTracker.Notify_GenesChanged` (private, by name) | postfix | quirks from genes |
| `PawnGenerator.GeneratePawn(PawnGenerationRequest)` | postfix | quirks from genes |
| `Game.FinalizeInit` | postfix | quirks sweep on load |

## Features

### Meme
`1.7/Defs/MemeDefs/Memes_GeneticMastery.xml`: `GM_GeneticMastery`, exclusion tag `FleshAugmentation`
(so it excludes Transhumanist and Flesh Purity). `1.7/Patches/Precepts_GeneticMastery.xml` adds it to the
relevant precepts' required, conflicting and associated memes.

### Genes grant rjw-quirks quirks (`GeneticMastery.Quirks`)
Put `GrantQuirksExtension` on any GeneDef:
```xml
<modExtensions>
  <li Class="GeneticMastery.Quirks.GrantQuirksExtension"><quirks><li>Cumslut</li></quirks></li>
</modExtensions>
```
Pawns with that gene active get the quirk when the gene is added, when they are generated, and on game load
(so existing saves are covered). The quirk's own requirements still apply. The quirk stays if the gene is removed.
Currently applied to our two cum digestion genes (`1.7/Mods/RJWQuirks/Patches/Genes_GM_Quirks.xml`).

### Gene fabrication (at the vanilla gene assembler)
- `1.7/Patches/GeneAssembler_GM_Fabrication.xml` swaps the `GeneAssembler` thingClass for
  `Building_GeneAssemblerWithBills` (`GeneAssemblerBills.cs`: `Building_GeneAssembler` + `IBillGiver` + a saved
  `BillStack`) and adds the `ITab_GeneFabricationBills` tab. Saved buildings keep their saved class, so assemblers
  built before the mod was enabled must be rebuilt.
- Recipes `GM_FabricateGene` (Xenogermination) and `GM_FabricateArchiteGene` (Archogenetics), worked under
  **Research** via work giver `GM_DoBillsGeneFabricator` (`1.7/Defs/RecipeDefs/RecipeDefs_GM_GeneFabrication.xml`).
  `GeneFabricationRecipeExtension.archite` splits the gene list between them.
- `Bill_FabricateGene` stores the chosen gene, picked in `Dialog_PickGene` (card grid like the xenotype editor). Its
  "choose gene" button is on the bill's status line (`DoStatusLineInterface`), because the row's top line holds
  vanilla's delete / copy / reorder buttons.
- `RecipeWorker_FabricateGene.GetIngredientCount` returns the per-gene counts: `GeneFabrication.CumCost` =
  max(min, (complexity + |metabolism|) x per point), x archite multiplier for archite genes; archite capsules =
  `biostatArc`. On completion the bill places a one-gene `Genepack`.

### Gene sculpter (`GeneSculpter.cs`, `GeneSculpterPatches.cs`)
`GM_GeneSculpter` (`1.7/Defs/ThingDefs_Buildings/`) is `Building_GeneSculpter : Building_GrowthVat` with
`CompGeneSculpterPod : CompBiosculpterPod` on it, so both halves keep vanilla's jobs, ticking and effects.
- **One job at a time:** `GrowthBusy` (someone or something is selected for or in the vat) against the pod's occupant or
  queued pawn. While growth is busy the pod's nutrition is set to 0, which puts it in vanilla's `LoadingNutrition` state:
  cycles can't start, and vanilla's haul-to-container job still accepts the embryo. Otherwise it is 5 (full).
- **No nutrition on the vat side:** private `containedNutrition` is held at 1 while the tank has DNA (or growth is free),
  else 0, so running dry gives vanilla's biostarvation.
- **Saving:** both vanilla classes write `innerContainer` and `allowedNutritionSettings` on the same thing. The pod comp's
  data is wrapped in its own node, `gmSculpterPod`.
- **Cum tank:** `CompDnaTank : CompRefuelable` (fuel `Cumpilation_Cum`, no burn, no eject). An empty `PostDestroy` stops
  vanilla from dropping the fuel as items. `StartReason(cost)`: a cycle needs min(price, target level) in the tank; the
  target minus 1, because haulers stop when less than 1 is missing.
- **Drain:** `BeginDrain` stores the price; each tick `GeneSculpting.PayStep` takes `owed x speed / ticks left`, so it follows
  speed changes and rushes (`AddToPrice`). With less than that in the tank it pays what there is and gets only that far: `CompTick`
  gives vanilla's timer the rest of the step back. It never finishes unpaid, and never needs more than the tank holds at
  once. Consumed in lumps of 1 or more, because a per-tick amount is lost to float precision on a full tank.
- **Costs:** `GeneSculpting.Price(complexity, days)` = max(`minComplexity`, complexity) x `dnaPerPoint` x days, with a cycle's own
  `durationDays`; `DnaCostFor` of each gene cycle; `ExtractionYield`.
- **Cycles:** ours are in the def. `GeneSculpterSetup` copies every `CompProperties_BiosculpterPod_BaseCycle` of the vanilla
  pod at startup, so cycles that mods patch onto it come along. It also fills vanilla's `cachedPodDefs` without our def,
  or "carry to biosculpter pod" would offer ours.
- **Work givers** (`1.7/Defs/WorkGiverDefs/`): vanilla looks for growth vats by def, so enter, carry and embryo hauling
  have subclasses or copies for our def. Unlike vanilla's, the carry one allows mechs (`canBeDoneByMechs`), so a lifter
  can bring a child when no colonist can haul.
- **Build menu:** `PlaceWorker_GeneSculpter.IsBuildDesignatorVisible`, not the meme's `addDesignators`, so that the meme
  setting applies.
- **Drawing (`DrawAt`):** the vanilla pod graphic, the embryo, then the vat's glass (`GrowthVatTop`, thinned to 30%, it is
  teal) over the window. Upright, the glass texture ends in a metal cap that would hide the pod's handle, so it is drawn with
  a mesh that crops it (`GlassWithoutCap`). `DrawFluid` puts the fluid in front of and behind the
  pod's window, since the pod texture's window is half-opaque dark. `SculpterWindow` builds its meshes: the window's outline,
  measured from the textures, cut at 1/50 steps of the fill level (`Fuel / TargetFuelLevel`) and cached. `SculpterScreens` draws the terminal
  and the pulse monitor on the white panels: own textures in `1.7/Textures/GeneticMastery/GeneSculpter/`, made by
  `Tools/IconTool/make_sculpter_screens.py`; the pulse is one line texture, lit piece by piece in real time.

### Gene cycles (`GeneCycles.cs`)
Shared base `CompBiosculpterPod_GeneCycle`: the meme rule (setting) and the DNA cost.
- `CompBiosculpterPod_ItemCycle`: base of the two cycles that use up an item (holder, eject gizmo, fetch job, saving).
- `CompBiosculpterPod_ImplantXenogermCycle` (`XenogermCycle.cs`, key `gm_implantXenogerm`): vanilla's
  `GeneUtility.ImplantXenogermItem`, without the surgery's coma. `lengthFactor` 6 = six gene cycles. Cost = the price
  rule on endogene + xenogerm complexity, for `xenogermDays` (3). Cancels a surgery bill planned with the same xenogerm.
- `CompBiosculpterPod_ImplantGenepackCycle` (key `gm_implantGenepack`) lists spawned genepacks and those inside
  `CompGenepackContainer`s. `JobDriver_ImplantGenepack` fetches the chosen one, loads it into the comp's own
  `ThingOwner`, then gives the vanilla enter job. On completion the new genes are added as xenogenes and the genepack
  is destroyed. An interrupted cycle leaves the genepack inside, with an eject gizmo. Blocked if total metabolism would
  go under `GeneTuning.BiostatRange.min`. Cost = the price rule on the total complexity after the implant, for 1 day.
- `CompBiosculpterPod_RemoveGeneCycle` (key `gm_removeXenogene`): takes a xenogene or an endogene (`germline` flag, saved
  as `gmRemoveGermline`, since a pawn can have one def in both lists). Cost = fabrication cost x removal factor.
- `CompBiosculpterPod_ExtractDnaCycle` (key `gm_extractDna`): adult prisoners only, not with `XenogermReplicating`, ordered by right-clicking the prisoner
  (`FloatMenuOptionProvider_ExtractDna`; vanilla finds providers by subclass) through vanilla's carry job. The meme is
  checked on the hauler. It kills the prisoner on the last tick and adds `ExtractionYield`, up to the tank's capacity;
  thoughts as for `PawnExecutionKind.OrganHarvesting`.

### DNA rush (`DnaRush.cs`)
`CompDnaRush` keeps `steps` (saved as `gmRushSteps`) and who they were bought for (`gmRushedPawn`); they reset when that pawn
is gone. One gizmo adds a step (+25%, `StepBonus`) up to `rushMaxSteps`, for 25% of `CyclePrice` (added to what the cycle owes)
or one day's growth DNA (paid at once), x `rushCostFactor`. An extraction has no price: 25% of one day, paid at once.
  - In a cycle: the `CycleSpeedFactor` postfix. Vanilla's `CompTick` subtracts that factor from the private
    `currentCycleTicksRemaining`, so it stacks with vanilla's factors and the time shown.
  - For a growing child (not embryos): every 250 ticks while powered it adds `severityPerDay x bonus` to
    the `VatLearning` hediff (vanilla's `Learn` fires at max severity) and, for children with
    `canGainGrowthPoints`, adds growth points: private `GrowthPointsPerDayAtLearningLevel(1)` x bonus, scaled from
    outside aging (`ChildAgingMultiplier`) to vat aging (`AgeTicksPerTickInGrowthVat` x `GrowthVatOccupantSpeed`).
    Vanilla vat children earn no growth points at all: they only come from `Need_Learning.NeedInterval`, and needs
    are frozen in the vat.
  - DNA-simulated backstories (`DNASimulation.cs`, `1.7/Defs/BackstoryDefs/Backstories_GM_DNASimulated.xml`): the
    rush that reaches `DNASimulation.RushesNeeded` (4) on a juvenile adds the hidden hediff `GM_DNASimulated`
    (`1.7/Defs/HediffDefs/Hediffs_GM_DNASimulated.xml`, invisible stage). Vanilla sets both backstory slots of a
    colonist in `LifeStageWorker_HumanlikeAdult.Notify_LifeStageStarted` when the juvenile stage ends (13): the
    childhood from category `VatGrown` if `vatGrowTicks` > 1,200,000, else `AdultColonist`/`AdultTribal`, then the
    adulthood from the latter if empty. Our postfix (same condition: previous stage juvenile, colonist) removes the
    hediff and, if the new childhood is in `VatGrown`, sets `GM_DNASimulatedChild` and `GM_DNASimulatedAdult`
    (category `GM_DNASimulated`, `requiresSpawnCategory`, so never random) and adds their `skillGains` to the skills
    itself, since vanilla applies backstory skill gains only at generation. +4 Social each.

### Mod settings (`Settings.cs`)
`GMSettings`, saved by `GeneticMasteryMod`. Costs and the meme toggle are read live. Work amount, cycle length,
tank size and hypervirility's meme lock (`RecipeDef.memePrerequisitesAny`, any of the colony's ideoligions) live in defs: `ApplyToDefs` writes them at startup (`[StaticConstructorOnStartup]`) and whenever the
settings window closes (`WriteSettings`).

### Cum nutrition (reimplements the Nutritious Cum mod)
- Stats `GM_CumNutritionFactor`, `GM_NonCumNutritionFactor` (scale food nutrition; patch on
  `FoodUtility.NutritionForEater`, stat cached 250 ticks) and `GM_StuffedNutritionPerHour` (fed by
  `HediffComp_StuffedNutrition`, patched onto Cumpilation's `Cumpilation_Cumstuffed` hediff).
- Genes `GM_CumDigestion` (cum x2.5) and `GM_HyperCumDigestion` (cum x5, other food x0.2), mutually exclusive.
  Their icons are the vanilla ones, tinted milky white at startup by the `WhitenedIcon` extension (`WhitenedIcon.cs`).
- Stomachs `GM_CumDigestionStomach` (bionic) and `GM_CumslutStomach` (prosthetic), same effects as the genes.
- `Cumpilation_Cum` preferability is set to `RawTasty`. Marked `incompatibleWith` the old `sugg.nutritious.cum`.

### Virile gene and hypervirility (`Virile.cs`)
Gene `GM_RisingYield` / `Gene_RisingYield` (first names, both written in saves), label "virile"; drug `GM_HypervirilityDrug`, label "hypervirility pill" (recipe needs `DrugProduction` and the meme), with
hediff `GM_Hypervirility` (`HediffComp_Virile`, 3 days per dose, no maximum severity). Both call
`Virility.Tick`: every 250 ticks, for adults, it adds (`virileSpeed` - 1) times what Cumpilation itself does in that time, to
`Cumpilation_BlueBalls` (rate read from the parts' `HediffComp_SpawnOtherHediffOverTime`, including its blocking by drained) and
to `Cumpilation_Drained` (rate from its `HediffComp_SeverityPerDay`). Gene and drug each add their share, so together
x(2 x `virileSpeed` - 1) = x7. It never writes `partFluidMultiplier`. Does nothing with Cumpilation's oscillation setting off.

### Output cap (`OutputCap.cs`)
Postfix on `HediffComp_SexPart.GetFluidMultiplier`, which `FluidAmount` and `FluidMultiplier` both go through, after
the pawn's bonuses (fix 8). If a penis's raw fluid is over `maxCumPerOrgasm` x 25 (1000 cum, 0 = off), it is scaled down to that; each penis has its own cap.
`partFluidMultiplier` is not touched. `CumSpill` suspends the cap while RJW feeds a swallowed share, which it
sets by scaling the part and which is within the cap already.

### Fluid stats in the info card (`FluidStats.cs`)
Read-only. RJW keeps `partFluidMultiplier` on the part (`HediffComp_SexPart`; copied to `CompThingBodyPart` when
removed and back when installed), so it travels on transplant, but RJW only shows it in dev mode or a tooltip. We add
"Fluid multiplier (part)", "(pawn)" (`PawnFluid.Factor`) and "(total)" (`FluidMultiplier`: part x pawn x type base x size x body size x age) to the
`RJW_GenitalStats` category, and the part value to the removed item's Implant stats.

### The Mad Scientist scenario (`ScenarioDefs/`, `ScenPart_StartingGoodwill.cs`)
- `GM_MadScientist` (`Scenarios_GM.xml`) copies Biotech's `Mechanitor` scenario. The starting pawn kind
  `GM_MadScientist` (`PawnKindDefs/PawnKinds_GM.xml`) inherits `MechanitorBase`, fixes the childhood with
  `fixedChildBackstories` (`MadScientist47`, which forces Psychopath) and the adulthood with `fixedAdultBackstories`
  (`MadScientist22`), and clears the inherited forced Recluse.
  Vanilla would hand out a pre-made character instead 25% of the time; `FixedBackstories.cs` corrects that.
- `StartingResearch` finishes prerequisites itself; `Electricity` is listed anyway for clarity.
- `ScenPart_StartingGoodwill` (`GM_StartingGoodwill`, editor-usable, max 1): in `PostGameStart`, lowers every
  goodwill faction's relation with the player to at most `goodwill` (both sides, `CheckKindThresholds`, no letters),
  like `Faction.ChangeGoodwill_Debug`. Skips `permanentEnemy` factions: `CanChangeGoodwillFor` refuses them anyway, and
  initial relations take the lower of both sides, so a player-side setting can't make pirates friendly.
  Afterwards vanilla's `CheckReachNaturalGoodwill` drifts goodwill below natural - 50 up by 10 every 3,000,000 ticks.
- Day-1 test subject: vanilla `ScenPart_CreateIncident` with RJW's `NymphVisitor` (`minDays` 1, no repeat). It calls
  `IncidentWorker.TryExecute`, which skips `CanFireNowSub`, so RJW's `NymphWild` setting doesn't block it; if the
  incident fails (no edge spawn point), the part gives up instead of retrying.
- `ScenPart_StartingGenepack` (`GM_StartingGenepack`): a genepack with a chosen gene; vanilla's part makes a random one.
- `GM_ShuttleWreckage`: vanilla's ship chunk graphics, 200 steel at 75% when deconstructed, dropped by
  `IncidentWorker_ShuttleDebris` (incidents `GM_ShuttleDebris` and `GM_ShuttleDebrisLast`, 3 pieces each, base chance 0). The
  scenario starts them with `ScenPart_CreateIncident` after 2 and 3 days. All three incident parts have `visible` false.
- Ideoligion preset `GM_GeneticMasters` (`MemeDefs/IdeoPresets_GM.xml`): only the meme; a scenario cannot force an
  ideoligion without code (`Scenario.GetFirstConfigPage` always adds `Page_ChooseIdeoPreset`).

### Cum balance: fixes to other mods
Flaws in other mods' cum collection that broke this mod's economy (one collection method paying many times more
than the others). The rule: fix outright bugs, keep the other mods' design and numbers. Every patch:
- has its own Harmony category, applied in a try/catch (`CumBalance.TryPatchCategory`), so a changed target only
  logs a warning and turns that fix off;
- has a settings toggle (`GMSettings.cb*`, section "Cum balance"), read live, so it can be turned off in game (not fix 8: the
  bonuses would be lost or doubled halfway);
- says in its doc comment what upstream does and when to remove it.

To remove a fix once upstream has fixed it: delete its patch class, its category from `CumBalance.PatchAll` (or the
integration's `HarmonyInit`), its `cb*` setting and its `GM_SettingCb*` keys, and its row below.

| # | Category | Target (mod) | Kind | Upstream flaw | Ours | Remove when |
|---|---|---|---|---|---|---|
| 1 | `GM.CumBalance.BucketSplit` | `Cumpilation.Gathering.GatheringUtility.FillFluidGatherers` (Cumpilation) | prefix, replaces | every bucket in range makes items from the whole orgasm (split formula `amount / (n-1) + 1`, rounded up per bucket), so each extra bucket adds cum | items made once per orgasm per genital at upstream's rate and rounding, shared evenly; with no bucket, offered to `CumBalance.ExtraSinks` (fix 3) | Cumpilation makes items once per orgasm |
| 2 | `GM.CumBalance.Overflow` | `Cumpilation.Cumflation.JobDriver_OverflowingCumflation.SpawnFilth` (Cumpilation, private) | prefix | over 1.0 cumflation, each 0.075 severity sprayed is one floor filth (about 1/15 of leaking it) and nothing catches it | worth `FluidAmountRequiredToCumflatePawn x 0.075 x leakMult x LeakMult` (the leak rate), into `ExtraSinks` (onahole bed), else buckets in range (random rounding); upstream sprays what is left | Cumpilation collects overflow |
| 5 | `GM.CumBalance.MutualMasturbation` | `Cumpilation.Common.FluidUtility.IsSexWithFluidFlyingAround` (Cumpilation) | postfix | mutual masturbation is missing from the "cum flies around" list, so buckets never catch it | true for `MutualMasturbation` (also enables bukkake for it, as for handjobs) | Cumpilation lists it |
| 6 | `GM.CumBalance.Spill` | `rjw.SexUtility.TransferFluids` (RJW) | prefix + finalizer | (ledger) | opens a per-orgasm ledger (fluid left per giving genital, same roles as Cumpilation's postfixes: `props.pawn` gives to `props.partner`, only for its cumflation/stuffing sex types and enabled systems); the finalizer, after every postfix, spills what is left (`CumSpill.Spill`) | Cumpilation spills excess |
| 6 | `GM.CumBalance.Spill` | `rjw.SexUtility.IngestFluids` (RJW) | prefix + finalizer | oral feeds the whole load; the food need clamps the excess away (3000 fluid = 120 cum items = 2.4 nutrition) | feeds only what the food need has room for (`(MaxLevel - CurLevel) / (NutritionForEater(cum) x consumableFluidRatio)`, so cum digestion genes count), by scaling the part's `partFluidMultiplier` for the call and restoring it in the finalizer; takes that from the ledger. Also lowers `fluid.baseNutritionCost` for the call to at most giver food / amount: RJW caps the swallowed amount at what the giver can pay, and cum has no cost set (RJW default 1 nutrition per mL), so a blowjob fed one cum item whatever the load; the giver's payment is unchanged by this (fluids with ingestion doers excluded) | RJW caps feeding |
| 6 | `GM.CumBalance.Spill` | `Cumpilation.Cumflation.CumflationUtility.CumflatePawn` (Cumpilation) | prefix, replaces | adds the whole load (clamped at 3.0, the rest vanishes), then the overflow job sprays down to 1.0 | upstream's checks and hooks, but fills only up to 1.0 + `overflowAllowance` (0.25: about 4 sprays); takes from the ledger | Cumpilation spills excess |
| 6 | `GM.CumBalance.Spill` | `Cumpilation.Cumflation.StuffingUtility.StuffPawn` (Cumpilation) | prefix, replaces | adds up to 1.0 and shrinks other stuffing hediffs to fit; the rest vanishes | upstream's checks and hooks, fills only the room under `GetMaximumCombinedStuffingSeverity`; takes from the ledger | Cumpilation spills excess |
| 3 | `GM.CumBalance.OnaholePartnerBed` | `RJW_Onahole.Patches.SexUtility_Patch.CumFilthGenerator_Prefix` (RJW Onahole Extension) | prefix | orgasm filth goes into a bed only if the pawn is bound to it or stands in or next to it | if that finds nothing but the sex partner (`JobDriver_Sex.Partner`) is bound to a bed with a collector, upstream's loop into that bed | the extension checks the partner's bed |
| 3 | (no patch) | `OnaholeSink` in `CumBalance.ExtraSinks` | sink | (the bed only ever got RJW's filth amount, about fluid / 20) | takes fluid units, stores `fluid / FluidPerBedUnit` via `Building_OnaholeBed.TryStoreCum`, again while it keeps taking fluid, then `TryConvertFilth` once more if the fluid is on auto-convert (upstream converts only the part that fit before the capacity, `maxFluidStorage`, ran out, so a big load left the overflow unconverted until the next arrival); bed = pawn's, else partner's, else adjacent | (ours) |
| 9 | `GM.CumBalance.OnaholeBedCap` | `RJW_Onahole.Comps.CompCumCollector.TryStoreFilth` (RJW Onahole Extension) | prefix + postfix | the collector converts to items as it stores, so it never fills up and one bed takes a load of any size | takes at most `DeviceCap.RoomIn` items per tick; reports the rest as refused (see the notes) | (ours: balance, keep it) |
| 4a | `GM.CumBalance.LivingCumbucket` | `CumpilationPatcher.Patch_ProcessingCumbucket.PostFix` (RJW Genes' Cumpilation add-on, internal class, by name) | prefix, replaces | severity drops by `stacks / 50`, integer division, so 0 below 50 cum: it never empties; reservoir piles get the whole remainder each | same output (severity x 1.5, max 75 below severity 10) and rate (`stacks / 50f`), piles of at most a stack | rjw-genes divides by `50f` |
| 4b | `GM.CumBalance.LivingCumbucket` | `CumpilationPatcher.Patch_LivingCumbucket_StackHediff.PostFix` (RJW Genes' Cumpilation add-on) | prefix, replaces | runs on each orgasm (it postfixes `SatisfyPersonal`) and fills a bucket from its partner on either pawn's orgasm | only the partner of the pawn who came, with that pawn's fluid, via upstream's `StackUpLivingCumbucket` | rjw-genes fills only from the pawn who came |
| 7 | `GM.CumBalance.FilthCap` | `Verse.FilthMaker.TryMakeFilth(IntVec3, Map, ThingDef, IEnumerable<string>, bool, ref Filth, FilthSourceFlags)` (vanilla, private; every public overload ends here) | prefix | nothing limits cum filth: RJW (each orgasm), Cumpilation (leaks, overflow) and our spill keep adding it, and lots of filth slows cleaning and the advanced buckets' room scans | if `cbFilthCap` and the def is a sex fluid's filth (`SexFluidDef.filth`, `FluidGatheringDef.filth`) and the map already holds `maxCumFilth` (300) of them in total (`listerThings.ThingsOfDef`, O(1)), no new filth: returns false; thickening filth already on the cell is always allowed | (ours: a performance cap, keep it) |
| 8 | `GM.CumBalance.PawnFluid` | `Cumpilation.Common.HediffComp_ChangeFluidfactorBasedOnSeverity` (`CompPostTick`, `CompPostPostRemoved`), `HediffComp_FluidAmountChange` (`CompPostPostAdd`, `CompPostPostRemoved`) (Cumpilation), `rjw.SexUtility.SatisfyPersonal` | prefixes, skip; prefix + finalizer | bonuses are multiplied into `partFluidMultiplier` and divided out later: wrong after a transplant or fluid reset, up to 33 s late after an orgasm, and counted by evergrowth's x100 limit | nothing is written. `PawnFluid.Factor` works the bonus out from the pawn's hediffs whenever a part's fluid is calculated. During `SatisfyPersonal` the amounts are held (`Hold`), so every mod's postfix gets the cum the orgasm started with | Cumpilation keeps them on the pawn |
| 8 | `GM.CumBalance.PawnFluidGenes` | `RJW_Genes.Gene_ChangeFluidAmount.PostAdd` / `PostRemove` (RJW Genes) | prefixes | the gene multiplies the parts once and divides them once, tracked by `has_been_fired`, which isn't saved | sets the flag so that upstream does neither; `PawnFluidGenes.Factor` (in `PawnFluid.ExtraFactors`) counts active genes for penis and vagina | rjw-genes keeps it on the pawn |
| 10 | `GM.CumBalance.FluidIncrease` | `Cumpilation.Fluids.Comp_BiosculpterPod_FluidIncreaseCycle.CycleCompleted` (Cumpilation) | prefix, replaces | x1.3 per cycle, without limit | `fluidIncreaseDays` (10) days of evergrowth's rate: penis x1.05 a day up to 100, vagina x1.025 a day; other parts upstream's factor | (ours: balance, keep it) |

Notes:
- Fixes 11 and 12 (fluid genes after a reload, evergrowth's order) and the first fixes 8 and 10 (refresh on orgasm, fluid reset)
  were replaced by the present fix 8. Cumpilation's fluid reset is unpatched: it sets the part to its def's
  `fluidMultiplier`, which RJW counts again, so a demon tentacle ends at x2 and a vagina at x0.5 instead of x1, and it undoes
  rjw-genes' fluid type genes.
- Fix 6, spill: order in one orgasm: swallowing (inside RJW's `TransferFluids` body), then Cumpilation's cumflation
  and stuffing postfixes, then the spill. Spill = what is left x `spillEfficiency` (0.75), into the receiver's
  onahole bed (`ExtraSinks`, receiver first), then buckets in range of the receiver (`SpawnInGatherers`, random
  rounding), then floor filth (Cumpilation's fluid per filth, max 45, only if RJW makes cum filth). A load
  that fits behaves as before. Called outside an open ledger (another mod calling `CumflatePawn`), the replaced
  methods spill their own excess at once. The four patches share one category, applied all or nothing
  (`TryPatchCategory` unpatches a half-applied category).
- Fix 1 with an onahole: cum that flies around goes to buckets if any are in range, else to the onahole bed (full
  fluid). Cum that goes inside someone (cumflation, stuffing) never goes to the bed; only RJW's spill filth does,
  as before. So each orgasm's fluid is caught by one thing.
- `CumBalance.GatherersFor` (used by fixes 1, 2 and 6) keeps Cumpilation's rule from
  `GatheringUtility.FindGatherersInRangeInRoom` (room cells within `MaxGatheringCheckDistance`, first building, pawn
  within its `range`) but scans only the radial cells around the pawn out to the largest bucket range, instead of
  every cell of the room (outdoors, the whole outdoor map: tens of thousands of cells per orgasm).
- `DeviceCap`: one device (bucket or bed) catches at most `maxCumPerDevice` items (250, 0 = off) per ejaculation. An
  ejaculation reaches a device through several calls (each genital, the direct catch, the spill, RJW's filth), all in one
  tick, so the tally is per device and tick; two pawns finishing in the same tick share it. Buckets are capped in
  `SpawnInGatherers`, which returns the fluid it had no room for. Order: flying cum goes buckets, then bed; a spill goes
  bed, then buckets, then floor filth. Flying cum makes no extra filth, since RJW already does for every orgasm. With fix 1 off, Cumpilation's own code fills
  the buckets without a cap.
- Fix 4a keeps upstream's 50 cum per severity. Filling is 100 fluid per severity per body size, so the gene pays
  12.5x Cumpilation's 25 fluid per cum. That is upstream's design and left for tuning.

### Cum bucket ranges (`CatchRange.cs`, `1.7/Patches/Cumpilation_GM_CatchRange.xml`)
Cumpilation never shows where its buckets work. The patch adds `CompProperties_GMCatchRange` and
`PlaceWorker_GMCatchRange` to `Cumpilation_CumBucket` and `Cumpilation_Advanced_Cum_Bucket`, and removes the
advanced bucket's `specialDisplayRadius` (its cleaning range, a plain white ring).
- Selected: the catch range (`FluidGatheringBuilding.range`: 3 basic, 4 advanced), clipped to the bucket's room,
  in `CatchColor` (#8fd3e0); the cleaning range (`PassiveFluidGathererCompProperties.range`, 10) in `CleanColor`.
  Cells are recomputed about once a second of game time.
- Placing: the same radii as plain rings (no room yet).
- Inspect pane lines, and a sentence added to the description of every def with `FluidGatheringBuilding`.

## Cum production in other mods (for balancing)
How the mods this one builds on turn sex into cum items (read from their 1.6 sources):
- RJW: fluid amount = 20 x part fluidMultiplier x body size x part size factor (x2 at max size) x
  `partFluidMultiplier` (random 0.75–1.25 at birth), lower past age 50.
- Cumpilation gatherers: one `Cumpilation_Cum` per 25 fluid per orgasm, rounded up from .5 (per bucket upstream;
  once per orgasm with cum balance fix 1).
- rjw-genes: *much fluid* x3 and *very much fluid* x15 (on the part upstream, on the pawn with fix 8). *Evergrowth*: daily,
  +0.1 size up to max and x1.05 `partFluidMultiplier`, only while it is under 100.
- Cumpilation: *lecithin* x1.5 for ~2 days; biosculpter *fluid increase* cycle x1.3 permanently per cycle, uncapped
  (with fix 10: x1.63, up to x100).
