# Genetic Mastery: technical notes

For modders, patchers and anyone curious how it works. The player guide is the [README](../README.md);
design decisions and their history are in [DESIGN.md](DESIGN.md).

## Layout
```
About/About.xml              mod metadata (packageId baconfrancis.geneticmastery)
LoadFolders.xml              1.7 only; optional integrations load via IfModActive
1.7/                         always loaded: Defs/, Patches/, Assemblies/ (core DLL)
1.7/Mods/RJWQuirks/          loaded only with rjw.quirks active (quirk integration DLL + patch)
Languages/English/Keyed/     all UI text (GM_* keys)
Source/GeneticMastery/       core C# project
Source/GeneticMastery.Quirks/  RJW Quirks integration project
Source/Directory.Build.props shared 1.7 build settings
Tools/ApiDump/               lists real 1.7 game API from metadata (types, members, signatures, private ones too)
Tools/IconTool/              icon helpers: background removal/crop/resize (logo), make_mod_icon.py (ModIcon.png from the logo)
docs/                        DESIGN.md (decisions), TECHNICAL.md (this file)
```

## Building
```bash
cd Source/GeneticMastery && dotnet build -c Release          # core
cd Source/GeneticMastery.Quirks && dotnet build -c Release   # rjw-quirks integration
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
Core: `new Harmony("baconfrancis.geneticmastery").PatchAll()` in `HarmonyInit` (`Nutrition.cs`).
Quirks: `baconfrancis.geneticmastery.quirks` (`GeneticMastery.Quirks/HarmonyPatches.cs`).

| Target | Kind | Why |
|---|---|---|
| `FoodUtility.NutritionForEater` | postfix | cum / non-cum nutrition factors |
| `BillUtility.MakeNewBill` | postfix | swap in `Bill_FabricateGene`, open the gene picker |
| `CompBiosculpterPod.CannotUseNowCycleReason` | postfix | our cycles' "can't start" reasons |
| `CompBiosculpterPod.CannotUseNowPawnCycleReason(Pawn, Pawn, Cycle, bool)` | postfix | meme, metabolism, tank, chosen pawn |
| `CompBiosculpterPod.TryAcceptPawn(Pawn, Cycle)` | prefix + postfix | price before, pay from the cum tank on success |
| `CompBiosculpterPod.CycleSpeedFactor` (getter) | postfix | cum rush: x(1 + 0.25 x rushes) |
| `LifeStageWorker_HumanlikeAdult.Notify_LifeStageStarted` | postfix | DNA-simulated backstories at 13 |
| `CompBiosculpterPod.ColorizeEffecter` (private, by name) | prefix | a rushed cycle glows milky white |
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

### Biosculpter gene cycles (`GeneCycles.cs`)
`1.7/Patches/BiosculpterPod_GM_GeneCycles.xml` adds to the vanilla `BiosculpterPod`:
- `CompBiosculpterPod_ImplantGenepackCycle` (key `gm_implantGenepack`). Its `CompFloatMenuOptions` offers
  "start gene implant cycle with a genepack…", listing spawned genepacks and those inside `CompGenepackContainer`s.
  `JobDriver_ImplantGenepack` (job `GM_ImplantGenepack`) fetches it (taking it out of the bank if needed), loads it
  into the comp's own `ThingOwner`, then queues the vanilla enter job (`EnterBiosculpterJob` + `PrepareCycleJob`).
  On completion the genepack's new genes are added as xenogenes and the genepack is destroyed. An interrupted cycle
  leaves the genepack in the pod, with an eject gizmo.
- Both item cycles share `CompBiosculpterPod_ItemCycle` (held item in a `ThingOwner`, saved under a fixed key per
  cycle: `gmGenepack`, `gmXenogerm`; eject gizmo; drop on destroy/uninstall). `JobDriver_ImplantGenepack` loads
  whatever it carries into the pod's item cycle whose `Accepts` takes it.
- `CompBiosculpterPod_ImplantXenogermCycle` (key `gm_implantXenogerm`, props `CompProperties_BiosculpterPod_XenogermCycle`
  so `ApplyToDefs` gives it `xenogermCycleDays`, default 2 = vanilla's average `XenogerminationComa`). Ordered from
  the xenogerm's right-click menu by `FloatMenuOptionProvider_XenogermInPod` (vanilla finds providers by subclass;
  nearest pod whose `OrderReason` is null) or from the pod's own menu. Shows vanilla's overwrite/metabolism warning
  (`ImplantXenogermWarning*` keys), cancels any vanilla implant bill holding the xenogerm, then job `GM_ImplantXenogerm`.
  On completion: `GeneUtility.ImplantXenogermItem` (xenotype + xenogenes replaced, `XenogermReplicating` added), no
  coma, xenogerm destroyed. No cum cost (`CumCostFor` null); meme rule as the other cycles.
- `CompBiosculpterPod_RemoveGeneCycle` (key `gm_removeXenogene`). Its menu lists the pawn's xenogenes; choosing one
  stores pawn + gene and issues the vanilla enter job.
- **Cum tank:** a `CompProperties_Refuelable` (fuel `Cumpilation_Cum`, no burn, ejectable, no out-of-fuel overlay).
  Nothing in vanilla reads it. `CompBiosculpterPod_GeneCycle.Tank` finds it by fuel filter, so another refuelable
  added by a different mod is left alone. Costs are checked against the tank in the reasons and paid in the
  `TryAcceptPawn` postfix.
- Rules (shared base `CompBiosculpterPod_GeneCycle`): meme (setting), xenogenes only, implant blocked if total
  metabolism would go under `GeneTuning.BiostatRange.min`. Implant cost = max(per point, total complexity after
  implant x per point); removal cost = fabrication cost x removal factor.
- Cum rush (`CumRush.cs`): `CompCumRushBase` holds the shared part: `steps` (saved as `gmCumRushSteps`), one gizmo
  that pays `rushCumPerStep` from the tank and adds a step (+25%, `StepBonus`) up to `rushMaxSteps`, the meme check
  and the inspect line. `CumTank` (same file) finds, checks and drains the tank for the rush and the gene cycles.
  - Pod, `CompCumRush`: offered while the pod is occupied. The `CycleSpeedFactor` getter postfix multiplies the
    result by 1 + bonus; vanilla's `CompTick` subtracts that factor from the private `currentCycleTicksRemaining`
    every tick, so it stacks with vanilla's speed factors and its inspect string's time left. Steps reset in
    `CompTick` once the pod is no longer occupied. The first step recolours vanilla's private `operatingEffecter`,
    which vanilla only colours when it creates it (`CompTick`, the only reader of `operatingColor`); the
    `ColorizeEffecter` prefix keeps it white when it is recreated, e.g. after loading.
  - Growth vat, `CompGrowthVatCumRush` (`1.7/Patches/GrowthVat_GM_CumRush.xml`, with a 1000 cum tank): offered while
    `SelectedPawn` is inside the vat (not for embryos). Saves the boosted child (`gmCumRushChild`); steps reset when
    that child is gone. Every 250 ticks, while the vat is `Working` and powered, it adds `severityPerDay x bonus` to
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
    itself, since vanilla applies backstory skill gains only at generation. +4 Social each in XML; a
    `[StaticConstructorOnStartup]` adds +4 `Sex` to both when RJW Sexperience's SkillDef `Sex` exists.

### Mod settings (`Settings.cs`)
`GMSettings`, saved by `GeneticMasteryMod`. Costs and the meme toggle are read live. Work amount, cycle lengths and
tank sizes (pod and growth vat) live in defs: `ApplyToDefs` writes them at startup (`[StaticConstructorOnStartup]`) and whenever the
settings window closes (`WriteSettings`).

### Cum nutrition (reimplements the Nutritious Cum mod)
- Stats `GM_CumNutritionFactor`, `GM_NonCumNutritionFactor` (scale food nutrition; patch on
  `FoodUtility.NutritionForEater`, stat cached 250 ticks) and `GM_StuffedNutritionPerHour` (fed by
  `HediffComp_StuffedNutrition`, patched onto Cumpilation's `Cumpilation_Cumstuffed` hediff).
- Genes `GM_CumDigestion` (cum x2.5) and `GM_HyperCumDigestion` (cum x5, other food x0.2), mutually exclusive.
- Stomachs `GM_CumDigestionStomach` (bionic) and `GM_CumslutStomach` (prosthetic), same effects as the genes.
- `Cumpilation_Cum` preferability is set to `RawTasty`. Marked `incompatibleWith` the old `sugg.nutritious.cum`.

### Fluid stats in the info card (`FluidStats.cs`)
Read-only. RJW keeps `partFluidMultiplier` on the part (`HediffComp_SexPart`; copied to `CompThingBodyPart` when
removed and back when installed), so it travels on transplant, but RJW only shows it in dev mode or a tooltip. We add
"Fluid multiplier (part)" and "(total)" (`FluidMultiplier`: part x type base x size x body size x age) to the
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
- Ideoligion preset `GM_GeneticMasters` (`MemeDefs/IdeoPresets_GM.xml`): only the meme; a scenario cannot force an
  ideoligion without code (`Scenario.GetFirstConfigPage` always adds `Page_ChooseIdeoPreset`).

## Cum production in other mods (for balancing)
How the mods this one builds on turn sex into cum items (read from their 1.6 sources):
- RJW: fluid amount = 20 x part fluidMultiplier x body size x part size factor (x2 at max size) x
  `partFluidMultiplier` (random 0.75–1.25 at birth), lower past age 50.
- Cumpilation gatherers: one `Cumpilation_Cum` per 25 fluid per orgasm, rounded up from .5.
- rjw-genes: *much fluid* x3 and *very much fluid* x15 on `partFluidMultiplier`, once when added. *Evergrowth*: daily,
  +0.1 size up to max and x1.05 `partFluidMultiplier`, only while it is under 100.
- Cumpilation: *lecithin* x1.5 for ~2 days; biosculpter *fluid increase* cycle x1.3 permanently per cycle, uncapped.
