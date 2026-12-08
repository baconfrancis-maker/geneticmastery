using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace GeneticMastery
{
	/// <summary>Properties for our biosculpter pod cycles. The vanilla base class has no public constructor.</summary>
	public class CompProperties_BiosculpterPod_GeneCycle : CompProperties_BiosculpterPod_BaseCycle
	{
	}

	/// <summary>
	/// Shared rules for the gene cycles (docs/DESIGN.md section 3): only pawns whose ideoligion has the
	/// Genetic Mastery meme may use them, and they only touch xenogenes. Both are started by right-clicking
	/// the pod with a pawn selected and picking a genepack or a gene. Their cum comes from the pod's cum tank
	/// (a vanilla CompRefuelable that haulers fill) and is taken when the pawn enters the pod.
	/// </summary>
	public abstract class CompBiosculpterPod_GeneCycle : CompBiosculpterPod_Cycle
	{
		protected CompBiosculpterPod Pod => parent.GetComp<CompBiosculpterPod>();

		/// <summary>The pod's cum tank: the refuelable comp that takes cum (another mod could add other fuel).</summary>
		public CompRefuelable? Tank
		{
			get
			{
				foreach (CompRefuelable comp in parent.GetComps<CompRefuelable>())
				{
					if (comp.Props.fuelFilter.Allows(GMDefOf.Cumpilation_Cum))
					{
						return comp;
					}
				}
				return null;
			}
		}

		/// <summary>Cum this pawn's cycle takes from the tank, or null while nothing is chosen.</summary>
		public abstract int? CumCostFor(Pawn pawn);

		/// <summary>Why the tank can't pay this cost, or null.</summary>
		protected string? TankReason(int cost)
		{
			float have = Tank?.Fuel ?? 0f;
			return have + 0.01f < cost ? "GM_TankTooLow".Translate(cost, Mathf.FloorToInt(have)) : null;
		}

		/// <summary>Takes the cost from the tank. Called when the pawn enters the pod.</summary>
		public void PayFromTank(int cost)
		{
			CompRefuelable? tank = Tank;
			if (tank != null && cost > 0)
			{
				tank.ConsumeFuel(Mathf.Min(cost, tank.Fuel));
			}
		}

		/// <summary>Sends the pawn into this cycle with the vanilla enter job.</summary>
		public bool TryOrderVanillaEnter(Pawn pawn, bool queueFirst)
		{
			CompBiosculpterPod pod = Pod;
			string? reason = pod.CannotUseNowPawnCycleReason(pawn, pawn, this, true);
			if (reason != null)
			{
				Messages.Message(reason, parent, MessageTypeDefOf.RejectInput, false);
				return false;
			}
			Job job = pod.EnterBiosculpterJob();
			pod.PrepareCycleJob(pawn, pawn, this, job);
			if (queueFirst)
			{
				pawn.jobs.jobQueue.EnqueueFirst(job, JobTag.Misc);
			}
			else
			{
				pawn.jobs.TryTakeOrderedJob(job, JobTag.Misc, false);
			}
			return true;
		}

		/// <summary>Why the cycle can't start at all right now, or null.</summary>
		public virtual string? CannotUseReason() => null;

		/// <summary>Why this pawn can't use the cycle, or null.</summary>
		public virtual string? CannotUseReason(Pawn biosculptee)
		{
			string? reason = PawnReason(biosculptee);
			if (reason != null)
			{
				return reason;
			}
			int? cost = CumCostFor(biosculptee);
			return cost.HasValue ? TankReason(cost.Value) : null;
		}

		/// <summary>The meme and gene checks only.</summary>
		protected static string? PawnReason(Pawn pawn)
		{
			if (GeneticMasteryMod.Settings.requireMeme && (pawn.Ideo == null || !pawn.Ideo.HasMeme(GMDefOf.GM_GeneticMastery)))
			{
				return "GM_CycleNeedsMeme".Translate(GMDefOf.GM_GeneticMastery.label.Named("MEME"));
			}
			return pawn.genes == null ? "GM_CycleNoGenes".Translate() : null;
		}

		/// <summary>Why the pod can't take this pawn now for any cycle (vanilla's own reasons), or null.</summary>
		protected string? PodReason(Pawn pawn)
		{
			CompBiosculpterPod pod = Pod;
			string? reason = pod.CannotUseNowReason() ?? pod.CannotUseNowPawnReason(pawn);
			if (reason == null && pod.State != BiosculpterPodState.SelectingCycle)
			{
				reason = "GM_PodNotReady".Translate();
			}
			return reason;
		}

		protected FloatMenuOption DisabledOption(string reason) =>
			new FloatMenuOption(Props.LabelCap + ": " + reason, null) { Disabled = true };

		/// <summary>Total complexity of the pawn's active genes (endogenes and xenogenes).</summary>
		protected static int Complexity(Pawn pawn) =>
			pawn.genes.GenesListForReading.Where(g => !g.Overridden).Sum(g => g.def.biostatCpx);

		/// <summary>Total metabolism of the pawn's active genes.</summary>
		protected static int Metabolism(Pawn pawn) =>
			pawn.genes.GenesListForReading.Where(g => !g.Overridden).Sum(g => g.def.biostatMet);
	}

	/// <summary>
	/// Adds the genes of a genepack to the occupant as xenogenes, next to the ones they have. The genepack is used up,
	/// and the tank pays 50 cum x the pawn's total complexity after the implant. The pawn fetches the genepack (from
	/// the ground or a gene bank), loads it and climbs in.
	/// </summary>
	public class CompBiosculpterPod_ImplantGenepackCycle : CompBiosculpterPod_GeneCycle, IThingHolder
	{
		private static int ImplantCumPerPoint => GeneticMasteryMod.Settings.implantCumPerPoint;

		private ThingOwner<Thing> holder;

		public CompBiosculpterPod_ImplantGenepackCycle()
		{
			holder = new ThingOwner<Thing>(this, true, LookMode.Deep, true);
		}

		public Genepack? Loaded => holder.Count > 0 ? holder[0] as Genepack : null;

		public ThingOwner GetDirectlyHeldThings() => holder;
		public void GetChildHolders(List<IThingHolder> outChildren) =>
			ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, GetDirectlyHeldThings());

		public void Load(Genepack genepack) => holder.TryAddOrTransfer(genepack, false);

		private void Eject()
		{
			if (parent.Spawned)
			{
				holder.TryDropAll(parent.InteractionCell, parent.Map, ThingPlaceMode.Near, null, null, true);
			}
		}

		private static List<GeneDef> NewGenes(Pawn pawn, Genepack pack) =>
			pack.GeneSet.GenesListForReading.Where(g => !pawn.genes.HasXenogene(g)).ToList();

		/// <summary>50 cum x the pawn's total complexity after the implant (metabolism not counted), at least 50.</summary>
		public static int ImplantCost(Pawn pawn, Genepack pack) =>
			System.Math.Max(ImplantCumPerPoint,
				(Complexity(pawn) + NewGenes(pawn, pack).Sum(g => g.biostatCpx)) * ImplantCumPerPoint);

		public override int? CumCostFor(Pawn pawn)
		{
			Genepack? pack = Loaded;
			return pack != null && pawn.genes != null ? ImplantCost(pawn, pack) : null;
		}

		/// <summary>Why this pawn can't take this genepack's genes (including the tank), or null.</summary>
		private string? GenepackReason(Pawn pawn, Genepack pack)
		{
			List<GeneDef> genes = NewGenes(pawn, pack);
			if (genes.Count == 0)
			{
				return "GM_AlreadyHasGenes".Translate();
			}
			int after = Metabolism(pawn) + genes.Sum(g => g.biostatMet);
			if (after < GeneTuning.BiostatRange.min)
			{
				return "GM_MetabolismTooLow".Translate(after, GeneTuning.BiostatRange.min);
			}
			return TankReason(ImplantCost(pawn, pack));
		}

		// Vanilla's own option for this cycle only works for a genepack left in the pod (an interrupted cycle).
		public override string? CannotUseReason() => Loaded != null ? null : "GM_NoGenepackLoaded".Translate();

		public override string? CannotUseReason(Pawn biosculptee)
		{
			string? reason = PawnReason(biosculptee);
			Genepack? pack = Loaded;
			return reason ?? (pack != null ? GenepackReason(biosculptee, pack) : null);
		}

		public override IEnumerable<FloatMenuOption> CompFloatMenuOptions(Pawn selPawn)
		{
			if (Loaded != null || !selPawn.IsColonistPlayerControlled)
			{
				yield break;
			}
			string? reason = PawnReason(selPawn) ?? PodReason(selPawn);
			if (reason != null)
			{
				yield return DisabledOption(reason);
				yield break;
			}
			yield return new FloatMenuOption("GM_ImplantGenepackOption".Translate(Props.LabelCap), () => ChooseGenepack(selPawn));
		}

		/// <summary>Genepacks the pawn could fetch: on the ground, or in a gene bank (then also the bank).</summary>
		private IEnumerable<(Genepack pack, Thing? bank)> AvailableGenepacks(Pawn pawn)
		{
			Map map = parent.Map;
			foreach (Thing thing in map.listerThings.ThingsOfDef(ThingDefOf.Genepack))
			{
				if (thing is Genepack pack && !pack.IsForbidden(pawn)
					&& pawn.CanReserveAndReach(pack, PathEndMode.ClosestTouch, Danger.Deadly))
				{
					yield return (pack, null);
				}
			}
			foreach (Building building in map.listerBuildings.allBuildingsColonist)
			{
				CompGenepackContainer? bank = building.GetComp<CompGenepackContainer>();
				if (bank == null || building.IsForbidden(pawn) || !pawn.CanReach(building, PathEndMode.Touch, Danger.Deadly))
				{
					continue;
				}
				foreach (Genepack pack in bank.ContainedGenepacks)
				{
					yield return (pack, building);
				}
			}
		}

		private void ChooseGenepack(Pawn pawn)
		{
			var options = new List<FloatMenuOption>();
			foreach ((Genepack pack, Thing? bank) in AvailableGenepacks(pawn))
			{
				string label = pack.LabelCap + (bank != null ? " (" + "GM_InGeneBank".Translate() + ")" : "")
					+ " - " + "GM_FabricationCost".Translate(ImplantCost(pawn, pack));
				string? reason = GenepackReason(pawn, pack);
				if (reason != null)
				{
					options.Add(new FloatMenuOption(label + ": " + reason, null, pack, Color.white) { Disabled = true });
					continue;
				}
				Genepack p = pack;
				Thing? b = bank;
				options.Add(new FloatMenuOption(label, () => OrderImplant(pawn, p, b), pack, Color.white));
			}
			if (options.Count == 0)
			{
				options.Add(new FloatMenuOption("GM_NoGenepacksAvailable".Translate(), null) { Disabled = true });
			}
			Find.WindowStack.Add(new FloatMenu(options));
		}

		private void OrderImplant(Pawn pawn, Genepack pack, Thing? bank)
		{
			Job job = JobMaker.MakeJob(GMDefOf.GM_ImplantGenepack, pack, parent, bank);
			job.count = 1;
			pawn.jobs.TryTakeOrderedJob(job, JobTag.Misc, false);
		}

		public override void CycleCompleted(Pawn occupant)
		{
			Genepack? pack = Loaded;
			if (pack == null || occupant.genes == null)
			{
				return;
			}
			List<GeneDef> genes = NewGenes(occupant, pack);
			foreach (GeneDef gene in genes)
			{
				occupant.genes.AddGene(gene, true);
			}
			holder.ClearAndDestroyContents();
			Messages.Message("GM_GenesImplanted".Translate(occupant.Named("PAWN"),
				string.Join(", ", genes.Select(g => g.label))), occupant, MessageTypeDefOf.PositiveEvent);
		}

		public override string Description(Pawn tunedFor)
		{
			string text = base.Description(tunedFor);
			Genepack? pack = Loaded;
			if (pack != null)
			{
				text += "\n\n" + "GM_LoadedGenepack".Translate(pack.LabelCap);
			}
			return text;
		}

		public override IEnumerable<Gizmo> CompGetGizmosExtra()
		{
			Genepack? pack = Loaded;
			if (pack == null || parent.Faction != Faction.OfPlayer || Pod.State == BiosculpterPodState.Occupied)
			{
				yield break;
			}
			yield return new Command_Action
			{
				defaultLabel = "GM_EjectGenepack".Translate(),
				defaultDesc = "GM_EjectGenepackDesc".Translate(pack.LabelCap),
				icon = pack.def.uiIcon,
				action = Eject,
			};
		}

		public override void PostDestroy(DestroyMode mode, Map previousMap)
		{
			base.PostDestroy(mode, previousMap);
			if (previousMap != null && holder.Count > 0)
			{
				holder.TryDropAll(parent.Position, previousMap, ThingPlaceMode.Near, null, null, true);
			}
		}

		public override void PostDeSpawn(Map map, DestroyMode mode)
		{
			base.PostDeSpawn(map, mode);
			// Uninstalled (minified): drop the genepack rather than carry it along hidden.
			if (mode != DestroyMode.Vanish && map != null && holder.Count > 0)
			{
				holder.TryDropAll(parent.Position, map, ThingPlaceMode.Near, null, null, true);
			}
		}

		public override void PostExposeData()
		{
			base.PostExposeData();
			Scribe_Deep.Look(ref holder, "gmGenepack", this);
			if (Scribe.mode == LoadSaveMode.PostLoadInit && holder == null)
			{
				holder = new ThingOwner<Thing>(this, true, LookMode.Deep, true);
			}
		}
	}

	/// <summary>Removes one chosen xenogene. The tank pays as much cum as fabricating that gene.</summary>
	public class CompBiosculpterPod_RemoveGeneCycle : CompBiosculpterPod_GeneCycle
	{
		public Pawn? target;
		public GeneDef? gene;

		public override int? CumCostFor(Pawn pawn) => gene != null ? GeneFabrication.RemovalCost(gene) : null;

		public override string? CannotUseReason() =>
			target == null || gene == null ? "GM_NoGeneChosen".Translate() : null;

		public override string? CannotUseReason(Pawn biosculptee)
		{
			string? reason = base.CannotUseReason(biosculptee);
			if (reason != null || target == null || gene == null)
			{
				return reason;
			}
			if (biosculptee != target)
			{
				return "GM_GeneRemovalOtherPawn".Translate(target.Named("PAWN"));
			}
			if (!biosculptee.genes.HasXenogene(gene))
			{
				return "GM_NoSuchXenogene".Translate(gene.label);
			}
			return null;
		}

		public override IEnumerable<FloatMenuOption> CompFloatMenuOptions(Pawn selPawn)
		{
			if (!selPawn.IsColonistPlayerControlled)
			{
				yield break;
			}
			string? reason = PawnReason(selPawn) ?? PodReason(selPawn);
			if (reason == null && selPawn.genes.Xenogenes.Count == 0)
			{
				reason = "GM_NoXenogenes".Translate();
			}
			if (reason != null)
			{
				yield return DisabledOption(reason);
				yield break;
			}
			yield return new FloatMenuOption("GM_RemoveGeneOption".Translate(Props.LabelCap), () => ChooseGene(selPawn));
		}

		private void ChooseGene(Pawn pawn)
		{
			var options = new List<FloatMenuOption>();
			foreach (Gene g in pawn.genes.Xenogenes)
			{
				GeneDef def = g.def;
				int cost = GeneFabrication.RemovalCost(def);
				string label = def.LabelCap + " - " + "GM_FabricationCost".Translate(cost);
				string? reason = TankReason(cost);
				if (reason != null)
				{
					options.Add(new FloatMenuOption(label + ": " + reason, null, def.Icon, def.IconColor) { Disabled = true });
					continue;
				}
				options.Add(new FloatMenuOption(label, () => OrderRemoval(pawn, def), def.Icon, def.IconColor));
			}
			Find.WindowStack.Add(new FloatMenu(options));
		}

		/// <summary>Sets the gene, then sends the pawn in with the vanilla enter job.</summary>
		private void OrderRemoval(Pawn pawn, GeneDef def)
		{
			target = pawn;
			gene = def;
			if (!TryOrderVanillaEnter(pawn, false))
			{
				target = null;
				gene = null;
			}
		}

		public override void CycleCompleted(Pawn occupant)
		{
			GeneDef? def = gene;
			target = null;
			gene = null;
			if (def == null || occupant.genes == null)
			{
				return;
			}
			Gene? found = occupant.genes.Xenogenes.FirstOrDefault(g => g.def == def);
			if (found != null)
			{
				occupant.genes.RemoveGene(found);
				Messages.Message("GM_GeneRemoved".Translate(occupant.Named("PAWN"), def.label),
					occupant, MessageTypeDefOf.PositiveEvent);
			}
		}

		public override string Description(Pawn tunedFor)
		{
			string text = base.Description(tunedFor);
			if (target != null && gene != null)
			{
				text += "\n\n" + "GM_ChosenGeneToRemove".Translate(gene.LabelCap, target.Named("PAWN"));
			}
			return text;
		}

		public override void PostExposeData()
		{
			base.PostExposeData();
			Scribe_References.Look(ref target, "gmRemoveTarget");
			Scribe_Defs.Look(ref gene, "gmRemoveGene");
		}
	}

	// ===== Vanilla hooks: our checks join the pod's own "can this cycle start" checks. =====

	[HarmonyPatch(typeof(CompBiosculpterPod), nameof(CompBiosculpterPod.CannotUseNowCycleReason))]
	internal static class Patch_CompBiosculpterPod_CannotUseNowCycleReason
	{
		private static void Postfix(CompBiosculpterPod_Cycle cycle, ref string __result)
		{
			if (__result == null && cycle is CompBiosculpterPod_GeneCycle gc)
			{
				__result = gc.CannotUseReason()!;
			}
		}
	}

	[HarmonyPatch(typeof(CompBiosculpterPod), nameof(CompBiosculpterPod.CannotUseNowPawnCycleReason),
		new[] { typeof(Pawn), typeof(Pawn), typeof(CompBiosculpterPod_Cycle), typeof(bool) })]
	internal static class Patch_CompBiosculpterPod_CannotUseNowPawnCycleReason
	{
		private static void Postfix(Pawn biosculptee, CompBiosculpterPod_Cycle cycle, ref string __result)
		{
			if (__result == null && biosculptee != null && cycle is CompBiosculpterPod_GeneCycle gc)
			{
				__result = gc.CannotUseReason() ?? gc.CannotUseReason(biosculptee)!;
			}
		}
	}

	/// <summary>The tank pays when the pawn actually enters the pod (priced before, paid only on success).</summary>
	[HarmonyPatch(typeof(CompBiosculpterPod), nameof(CompBiosculpterPod.TryAcceptPawn),
		new[] { typeof(Pawn), typeof(CompBiosculpterPod_Cycle) })]
	internal static class Patch_CompBiosculpterPod_TryAcceptPawn
	{
		private static void Prefix(Pawn pawn, CompBiosculpterPod_Cycle cycle, out int __state)
		{
			__state = cycle is CompBiosculpterPod_GeneCycle gc && pawn != null ? gc.CumCostFor(pawn) ?? 0 : 0;
		}

		private static void Postfix(CompBiosculpterPod_Cycle cycle, bool __result, int __state)
		{
			if (__result && __state > 0 && cycle is CompBiosculpterPod_GeneCycle gc)
			{
				gc.PayFromTank(__state);
			}
		}
	}

	// ===== The pawn fetches a genepack and loads it into the pod; the vanilla enter job does the rest =====

	public class JobDriver_ImplantGenepack : JobDriver
	{
		private const TargetIndex PackInd = TargetIndex.A;
		private const TargetIndex PodInd = TargetIndex.B;
		private const TargetIndex BankInd = TargetIndex.C;

		private Thing Pod => job.GetTarget(PodInd).Thing;
		private CompBiosculpterPod? PodComp => (Pod as ThingWithComps)?.GetComp<CompBiosculpterPod>();
		private CompBiosculpterPod_ImplantGenepackCycle? Cycle =>
			(Pod as ThingWithComps)?.GetComp<CompBiosculpterPod_ImplantGenepackCycle>();

		public override bool TryMakePreToilReservations(bool errorOnFailed)
		{
			if (!pawn.Reserve(Pod, job, 1, -1, null, errorOnFailed))
			{
				return false;
			}
			Thing pack = job.GetTarget(PackInd).Thing;
			return pack == null || !pack.Spawned || pawn.Reserve(pack, job, 1, -1, null, errorOnFailed);
		}

		public override string GetReport() =>
			"GM_ImplantGenepackReport".Translate(job.GetTarget(PackInd).Thing?.LabelShort ?? "?");

		protected override IEnumerable<Toil> MakeNewToils()
		{
			this.FailOnDestroyedOrNull(PodInd);
			this.FailOn(() => Cycle == null || PodComp == null || PodComp.State != BiosculpterPodState.SelectingCycle);

			if (job.GetTarget(BankInd).IsValid)
			{
				// Take the genepack out of the gene bank.
				yield return Toils_Goto.GotoThing(BankInd, PathEndMode.Touch, false).FailOnDestroyedOrNull(BankInd);
				Toil take = ToilMaker.MakeToil("TakeGenepackFromBank");
				take.initAction = () =>
				{
					Thing pack = job.GetTarget(PackInd).Thing;
					CompGenepackContainer? bank = (job.GetTarget(BankInd).Thing as ThingWithComps)?.GetComp<CompGenepackContainer>();
					if (pack == null || bank == null || !bank.innerContainer.Contains(pack)
						|| !bank.innerContainer.TryTransferToContainer(pack, pawn.carryTracker.innerContainer, false))
					{
						EndJobWith(JobCondition.Incompletable);
					}
				};
				take.defaultCompleteMode = ToilCompleteMode.Instant;
				yield return take;
			}
			else
			{
				yield return Toils_Goto.GotoThing(PackInd, PathEndMode.ClosestTouch, false)
					.FailOnDespawnedNullOrForbidden(PackInd)
					.FailOnSomeonePhysicallyInteracting(PackInd);
				yield return Toils_Haul.StartCarryThing(PackInd, false, true, false, true, false);
			}

			yield return Toils_Goto.GotoThing(PodInd, PathEndMode.InteractionCell, false);
			yield return Toils_General.Wait(60, PodInd).WithProgressBarToilDelay(PodInd, false, -0.5f);
			Toil enter = ToilMaker.MakeToil("LoadGenepackAndEnter");
			enter.initAction = () =>
			{
				CompBiosculpterPod_ImplantGenepackCycle? cycle = Cycle;
				if (cycle == null || !(pawn.carryTracker.CarriedThing is Genepack pack))
				{
					EndJobWith(JobCondition.Incompletable);
					return;
				}
				cycle.Load(pack);
				// If the pawn can't go in now, the genepack stays in the pod for the vanilla cycle option or eject.
				if (!cycle.TryOrderVanillaEnter(pawn, true))
				{
					Messages.Message("GM_CouldNotEnterPod".Translate(pawn.Named("PAWN")), Pod, MessageTypeDefOf.RejectInput, false);
				}
			};
			enter.defaultCompleteMode = ToilCompleteMode.Instant;
			yield return enter;
		}
	}
}
