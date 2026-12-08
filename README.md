# Genetic Mastery

*Humanity must evolve itself to perfection.* A RimJobWorld add-on for RimWorld **1.7**.

## Layout
```
About/About.xml              mod metadata (packageId baconfrancis.geneticmastery)
LoadFolders.xml              1.7 only; optional integrations load via IfModActive
1.7/                         always loaded (Defs/, Patches/, Assemblies/ for the core, when there is one)
1.7/Mods/RJWQuirks/          loaded only with rjw.quirks active
Source/                      C# projects; Directory.Build.props holds the shared 1.7 build settings
Tools/ApiDump/               lists real 1.7 game API (types, methods, private ones too)
```

## Building
```bash
cd Source/GeneticMastery && dotnet build -c Release          # core
cd Source/GeneticMastery.Quirks && dotnet build -c Release   # rjw-quirks integration
```
Each project writes its DLL straight into the matching `1.7/.../Assemblies/` folder.
If the game is somewhere else, add `-p:RimWorldDir=D:\path\to\RimWorld\`.

### Notes on 1.7
- 1.7 runs on **.NET 10 (CoreCLR)**: target `net10.0`. Game references are `Assembly-CSharp.dll`, `UnityStubs.dll`
  and `Waylith.dll` in the RimWorld root. Harmony comes from workshop item 2009463077 `/1.7/`.
- Most RJW mods still ship net472 DLLs from their `1.6/` folders, and they load fine on 1.7. Referencing them works,
  as long as our code doesn't touch members whose signatures use Unity types.
- The 1.7 API differs from 1.6 in places, e.g. `Pawn_GeneTracker.Notify_GenesChanged` is now private. Check with
  `cd Tools/ApiDump && dotnet run -- "../../../../Assembly-CSharp.dll" "<typeRegex>" "<memberRegex>"`.

## Features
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
A patch swaps the `GeneAssembler` class for `Building_GeneAssemblerWithBills` (adds a bill stack) and adds the
`ITab_GeneFabricationBills` tab. Bills are worked under **Research** via `GM_DoBillsGeneFabricator`.
Gene assemblers built before the mod was enabled keep the old class: deconstruct and rebuild them to get the tab.
Bills: *fabricate gene* (Xenogermination) and *fabricate archite gene* (Archogenetics). `Bill_FabricateGene` stores
the chosen gene, picked in `Dialog_PickGene`, a grid of gene cards like the vanilla xenotype editor.
`RecipeWorker_FabricateGene.GetIngredientCount` charges max(100, (complexity + |metabolism|) x 100) cum (x2 for archite genes), plus archite capsules.
On completion the bill spawns a one-gene genepack. New fabrication bills are swapped in by a postfix on
`BillUtility.MakeNewBill`.

### Biosculpter gene cycles
`1.7/Patches/BiosculpterPod_GM_GeneCycles.xml` adds two cycles to the vanilla pod (`GeneCycles.cs`):
`CompBiosculpterPod_ImplantGenepackCycle` (right-click option; `JobDriver_ImplantGenepack` fetches the genepack from
the ground or a gene bank, loads it and queues the vanilla enter job) and `CompBiosculpterPod_RemoveGeneCycle` (right-click
option, then the vanilla enter job). Both take their cum from a `CompRefuelable` cum tank on the pod (added by the
same patch); a postfix on `CompBiosculpterPod.TryAcceptPawn` pays when the pawn enters. Postfixes on `CompBiosculpterPod.CannotUseNowCycleReason` and
`CannotUseNowPawnCycleReason` add our rules: the meme, the metabolism limit, the chosen pawn.

### Mod settings
`Settings.cs`: `GMSettings` (saved by `GeneticMasteryMod`). Costs and the meme toggle are read live;
work amount, cycle length and tank size are written into the defs at startup and when the window closes
(`ApplyToDefs`). Defaults are the balance in `docs/DESIGN.md`.

### Cum nutrition (reimplements the Nutritious Cum mod)
- Stats `GM_CumNutritionFactor`, `GM_NonCumNutritionFactor` (scale food nutrition; patch on `FoodUtility.NutritionForEater`)
  and `GM_StuffedNutritionPerHour` (fed by a comp patched onto Cumpilation's `Cumpilation_Cumstuffed` hediff).
- Genes `GM_CumDigestion` (cum x2.5) and `GM_HyperCumDigestion` (cum x5, other food x0.2), mutually exclusive.
- Stomachs `GM_CumDigestionStomach` (bionic) and `GM_CumslutStomach` (prosthetic), same effects as the genes.
- Cum is `RawTasty`. Marked `incompatibleWith` the old `sugg.nutritious.cum`.

## Credits
- **Nutritious Cum** by **sugg** (https://gitgud.io/nazeeeem/nutritious-cum): the cum digestion genes, the stomachs
  and "nutrition while cumstuffed" are based on that mod's features and numbers. They're reimplemented here for
  RimWorld 1.7 with new code; no code or art was copied. Thanks to sugg for the original idea and design.

## License
MIT (see `LICENSE`): anyone may use, change and redistribute this mod, including its logo, as long as the
copyright notice is kept. This covers only this mod's own files. RimWorld's textures, which the mod uses by path,
are not included and stay Ludeon's. The mods it depends on keep their own licenses (Cumpilation: AGPL-3.0;
RJW and RJW Quirks: MIT); none of their code or files are included here. Nutritious Cum's features are
reimplemented in new code and credited in `About/About.xml`.
