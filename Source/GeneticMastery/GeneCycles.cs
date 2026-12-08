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
		/// <summary>A copy with its own ingredient list, so one pod can change its counts without touching others.</summary>
		public CompProperties_BiosculpterPod_GeneCycle CopyForOnePod()
		{
			var copy = (CompProperties_BiosculpterPod_GeneCycle)MemberwiseClone();
			copy.extraRequiredIngredients = extraRequiredIngredients?
				.Select(i => new ThingDefCountClass(i.thingDef, i.count)).ToList();
			return copy;
		}
	}

	/// <summary>
	/// Shared rules for the gene cycles (docs/DESIGN.md section 3): only pawns whose ideoligion has the
	/// Genetic Mastery meme may use them, and they only touch xenogenes. Both are started by right-clicking
	/// the pod with a pawn selected and picking a genepack or a gene.
	/// </summary>
	public abstract class CompBiosculpterPod_GeneCycle : CompBiosculpterPod_Cycle
	{
		protected CompBiosculpterPod Pod => parent.GetComp<CompBiosculpterPod>();

		// Each pod keeps its own copy of the properties so its cum count can follow the chosen gene or genepack.
		public override void Initialize(CompProperties props)
		{
			base.Initialize(props is CompProperties_BiosculpterPod_GeneCycle p ? p.CopyForOnePod() : props);
		}

		/// <summary>Cum the pawn must bring for the next cycle (vanilla extraRequiredIngredients).</summary>
		protected int CumCost
		{
			get => Props.extraRequiredIngredients?.FirstOrDefault(i => i.thingDef == GMDefOf.Cumpilation_Cum)?.count ?? 0;
			set
			{
				ThingDefCountClass? cum = Props.extraRequiredIngredients?.FirstOrDefault(i => i.thingDef == GMDefOf.Cumpilation_Cum);
				if (cum != null)
				{
					cum.count = value;
				}
			}
		}

		/// <summary>False (with a message) if the map holds less unforbidden cum than the cost, stored or not.</summary>
		protected bool EnoughCum(int cost)
		{
			int have = parent.Map.listerThings.ThingsOfDef(GMDefOf.Cumpilation_Cum)
				.Where(t => !t.IsForbidden(Faction.OfPlayer)).Sum(t => t.stackCount);
			if (have >= cost)
			{
				return true;
			}
			Messages.Message("GM_NotEnoughCum".Translate(cost, have), parent, MessageTypeDefOf.RejectInput, false);
			return false;
		}

		/// <summary>Sends the pawn into this cycle the vanilla way, which also gathers the cycle's ingredients.</summary>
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

		/// <summary>Total complexity of the pawn's active genes (endogenes and xenogenes).</summary>
		protected static int Complexity(Pawn pawn) =>
			pawn.genes.GenesListForReading.Where(g => !g.Overridden).Sum(g => g.def.biostatCpx);

		/// <summary>Why the cycle can't start at all right now, or null.</summary>
		public virtual string? CannotUseReason() => null;

		/// <summary>Why this pawn can't use the cycle, or null.</summary>
		public virtual string? CannotUseReason(Pawn biosculptee)
		{
			if (biosculptee.Ideo == null || !biosculptee.Ideo.HasMeme(GMDefOf.GM_GeneticMastery))
			{
				return "GM_CycleNeedsMeme".Translate(GMDefOf.GM_GeneticMastery.label.Named("MEME"));
			}
			if (biosculptee.genes == null)
			{
				return "GM_CycleNoGenes".Translate();
			}
			return null;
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

		/// <summary>Total metabolism of the pawn's active genes.</summary>
		protected static int Metabolism(Pawn pawn) =>
			pawn.genes.GenesListForReading.Where(g => !g.Overridden).Sum(g => g.def.biostatMet);
	}

	/// <summary>
	/// Adds the genes of a genepack to the occupant as xenogenes, next to the ones they have. The genepack is used up.
	/// The pawn fetches the genepack (from the ground or a gene bank) and loads it; then the vanilla enter job
	/// gathers the cum (50 x the pawn's complexity after the implant) and the pawn climbs in.
	/// </summary>
	public class CompBiosculpterPod_ImplantGenepackCycle : CompBiosculpterPod_GeneCycle, IThingHolder
	{
		private ThingOwner<Thing> holder;

		public CompBiosculpterPod_ImplantGenepackCycle()
		{
			holder = new ThingOwner<Thing>(this, true, LookMode.Deep, true);
		}

		public Genepack? Loaded => holder.Count > 0 ? holder[0] as Genepack : null;

		public ThingOwner GetDirectlyHeldThings() => holder;
		public void GetChildHolders(List<IThingHolder> outChildren) =>
			ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, GetDirectlyHeldThings());

		/// <summary>Loads the genepack and prices the cycle for the pawn who will take it.</summary>
		public void Load(Genepack genepack, Pawn pawn)
		{
			CumCost = ImplantCost(pawn, genepack);
			holder.TryAddOrTransfer(genepack, false);
		}

		private void Eject()
		{
			if (parent.Spawned)
			{
				holder.TryDropAll(parent.InteractionCell, parent.Map, ThingPlaceMode.Near, null, null, true);
			}
		}

		private static List<GeneDef> NewGenes(Pawn pawn, Genepack pack) =>
			pack.GeneSet.GenesListForReading.Where(g => !pawn.genes.HasXenogene(g)).ToList();

		/// <summary>Why this pawn can't take this genepack's genes, or null.</summary>
		public const int ImplantCumPerPoint = 50;

		/// <summary>50 cum x the pawn's total complexity after the implant (metabolism not counted), at least 50.</summary>
		public static int ImplantCost(Pawn pawn, Genepack pack) =>
			System.Math.Max(ImplantCumPerPoint,
				(Complexity(pawn) + NewGenes(pawn, pack).Sum(g => g.biostatCpx)) * ImplantCumPerPoint);

		private static string? GenepackReason(Pawn pawn, Genepack pack)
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
			return null;
		}

		// Vanilla's own option for this cycle only works for a genepack left in the pod (an interrupted cycle).
		public override string? CannotUseReason() => Loaded != null ? null : "GM_NoGenepackLoaded".Translate();

		public override string? CannotUseReason(Pawn biosculptee)
		{
			string? reason = base.CannotUseReason(biosculptee);
			Genepack? pack = Loaded;
			return reason ?? (pack != null ? GenepackReason(biosculptee, pack) : null);
		}

		public override IEnumerable<FloatMenuOption> CompFloatMenuOptions(Pawn selPawn)
		{
			if (Loaded != null || !selPawn.IsColonistPlayerControlled)
			{
				yield break;
			}
			string? reason = base.CannotUseReason(selPawn) ?? PodReason(selPawn);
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
			if (!EnoughCum(ImplantCost(pawn, pack)))
			{
				return;
			}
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
			int cost = CumCost;
			Scribe_Values.Look(ref cost, "gmImplantCost", ImplantCumPerPoint);
			CumCost = cost;
			Scribe_Deep.Look(ref holder, "gmGenepack", this);
			if (Scribe.mode == LoadSaveMode.PostLoadInit && holder == null)
			{
				holder = new ThingOwner<Thing>(this, true, LookMode.Deep, true);
			}
		}
	}

	/// <summary>
	/// Removes one chosen xenogene. Costs as much cum as fabricating that gene, through the cycle's vanilla
	/// extraRequiredIngredients (so the pawn brings it along like medicine for bioregeneration). Each pod keeps
	/// its own copy of the properties so the count can follow the chosen gene.
	/// </summary>
	public class CompBiosculpterPod_RemoveGeneCycle : CompBiosculpterPod_GeneCycle
	{
		public Pawn? target;
		public GeneDef? gene;

		private void UpdateCost() =>
			CumCost = gene != null ? GeneFabrication.CumCost(gene) : GeneFabrication.MinCumCost;

		private void Choose(Pawn? pawn, GeneDef? def)
		{
			target = pawn;
			gene = def;
			UpdateCost();
		}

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
			string? reason = base.CannotUseReason(selPawn) ?? PodReason(selPawn);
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
				string label = def.LabelCap + " (" + "GM_FabricationCost".Translate(GeneFabrication.CumCost(def)) + ")";
				options.Add(new FloatMenuOption(label, () => OrderRemoval(pawn, def), def.Icon, def.IconColor));
			}
			Find.WindowStack.Add(new FloatMenu(options));
		}

		/// <summary>Sets the gene, then sends the pawn the vanilla way, which also gathers the cum.</summary>
		private void OrderRemoval(Pawn pawn, GeneDef def)
		{
			Choose(pawn, def);
			if (!TryOrderVanillaEnter(pawn, false))
			{
				Choose(null, null);
			}
		}

		public override void CycleCompleted(Pawn occupant)
		{
			GeneDef? def = gene;
			Choose(null, null);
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
			if (Scribe.mode == LoadSaveMode.PostLoadInit)
			{
				UpdateCost();
			}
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
				CompBiosculpterPod? pod = PodComp;
				if (cycle == null || pod == null || !(pawn.carryTracker.CarriedThing is Genepack pack))
				{
					EndJobWith(JobCondition.Incompletable);
					return;
				}
				cycle.Load(pack, pawn);
				// The vanilla enter job gathers the cum and puts the pawn in. If it can't start, the genepack stays
				// in the pod for the vanilla cycle option or the eject button.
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
