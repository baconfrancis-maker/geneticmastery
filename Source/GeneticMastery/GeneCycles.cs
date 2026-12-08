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
	/// Genetic Mastery meme may use them, and they only touch xenogenes.
	/// </summary>
	public abstract class CompBiosculpterPod_GeneCycle : CompBiosculpterPod_Cycle
	{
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

		/// <summary>Total metabolism of the pawn's active genes.</summary>
		protected static int Metabolism(Pawn pawn) =>
			pawn.genes.GenesListForReading.Where(g => !g.Overridden).Sum(g => g.def.biostatMet);
	}

	/// <summary>
	/// Adds the genes of a loaded genepack to the occupant as xenogenes, next to the ones they have.
	/// The genepack is used up. A pawn hauls the chosen genepack into the pod first.
	/// </summary>
	public class CompBiosculpterPod_ImplantGenepackCycle : CompBiosculpterPod_GeneCycle, IThingHolder
	{
		private ThingOwner<Thing> holder;
		/// <summary>The genepack a hauler should bring, while none is loaded.</summary>
		public Genepack? wanted;

		public CompBiosculpterPod_ImplantGenepackCycle()
		{
			holder = new ThingOwner<Thing>(this, true, LookMode.Deep, true);
		}

		public Genepack? Loaded => holder.Count > 0 ? holder[0] as Genepack : null;

		public ThingOwner GetDirectlyHeldThings() => holder;
		public void GetChildHolders(List<IThingHolder> outChildren) =>
			ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, GetDirectlyHeldThings());

		public void Load(Genepack genepack)
		{
			holder.TryAddOrTransfer(genepack, false);
			wanted = null;
		}

		private void Eject()
		{
			if (parent.Spawned)
			{
				holder.TryDropAll(parent.InteractionCell, parent.Map, ThingPlaceMode.Near, null, null, true);
			}
		}

		private List<GeneDef> NewGenes(Pawn pawn, Genepack pack) =>
			pack.GeneSet.GenesListForReading.Where(g => !pawn.genes.HasXenogene(g)).ToList();

		public override string? CannotUseReason()
		{
			if (Loaded != null)
			{
				return null;
			}
			return wanted != null ? "GM_GenepackOnItsWay".Translate() : "GM_NoGenepackLoaded".Translate();
		}

		public override string? CannotUseReason(Pawn biosculptee)
		{
			string? reason = base.CannotUseReason(biosculptee);
			Genepack? pack = Loaded;
			if (reason != null || pack == null)
			{
				return reason;
			}
			List<GeneDef> genes = NewGenes(biosculptee, pack);
			if (genes.Count == 0)
			{
				return "GM_AlreadyHasGenes".Translate();
			}
			int after = Metabolism(biosculptee) + genes.Sum(g => g.biostatMet);
			if (after < GeneTuning.BiostatRange.min)
			{
				return "GM_MetabolismTooLow".Translate(after, GeneTuning.BiostatRange.min);
			}
			return null;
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
			if (parent.Faction != Faction.OfPlayer)
			{
				yield break;
			}
			Genepack? pack = Loaded;
			if (pack != null)
			{
				yield return new Command_Action
				{
					defaultLabel = "GM_EjectGenepack".Translate(),
					defaultDesc = "GM_EjectGenepackDesc".Translate(pack.LabelCap),
					icon = pack.def.uiIcon,
					action = Eject,
				};
				yield break;
			}
			yield return new Command_Action
			{
				defaultLabel = wanted != null ? "GM_ChangeGenepack".Translate() : "GM_LoadGenepack".Translate(),
				defaultDesc = wanted != null
					? "GM_LoadGenepackWanted".Translate(wanted.LabelCap)
					: "GM_LoadGenepackDesc".Translate(),
				icon = ThingDefOf.Genepack.uiIcon,
				action = ChooseGenepack,
			};
		}

		private void ChooseGenepack()
		{
			var options = new List<FloatMenuOption>();
			foreach (Thing thing in parent.Map.listerThings.ThingsOfDef(ThingDefOf.Genepack))
			{
				if (thing is Genepack pack && !pack.IsForbidden(Faction.OfPlayer))
				{
					options.Add(new FloatMenuOption(pack.LabelCap, () => wanted = pack, pack, Color.white));
				}
			}
			if (wanted != null)
			{
				options.Add(new FloatMenuOption("GM_CancelGenepack".Translate(), () => wanted = null));
			}
			if (options.Count == 0)
			{
				options.Add(new FloatMenuOption("GM_NoGenepacksOnMap".Translate(), null));
			}
			Find.WindowStack.Add(new FloatMenu(options));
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
			Scribe_References.Look(ref wanted, "gmWantedGenepack");
			if (Scribe.mode == LoadSaveMode.PostLoadInit && holder == null)
			{
				holder = new ThingOwner<Thing>(this, true, LookMode.Deep, true);
			}
		}
	}

	/// <summary>
	/// Removes one chosen xenogene from one chosen pawn. Costs cum, through the cycle's vanilla
	/// extraRequiredIngredients, so the pawn brings it along like medicine for bioregeneration.
	/// </summary>
	public class CompBiosculpterPod_RemoveGeneCycle : CompBiosculpterPod_GeneCycle
	{
		public Pawn? target;
		public GeneDef? gene;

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

		public override void CycleCompleted(Pawn occupant)
		{
			if (gene == null || occupant.genes == null)
			{
				return;
			}
			Gene? found = occupant.genes.Xenogenes.FirstOrDefault(g => g.def == gene);
			if (found != null)
			{
				occupant.genes.RemoveGene(found);
				Messages.Message("GM_GeneRemoved".Translate(occupant.Named("PAWN"), gene.label),
					occupant, MessageTypeDefOf.PositiveEvent);
			}
			target = null;
			gene = null;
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

		public override IEnumerable<Gizmo> CompGetGizmosExtra()
		{
			if (parent.Faction != Faction.OfPlayer)
			{
				yield break;
			}
			yield return new Command_Action
			{
				defaultLabel = "GM_ChooseGeneToRemove".Translate(),
				defaultDesc = target != null && gene != null
					? "GM_ChosenGeneToRemove".Translate(gene.LabelCap, target.Named("PAWN"))
					: "GM_ChooseGeneToRemoveDesc".Translate(),
				icon = gene != null ? gene.Icon : Props.Icon,
				defaultIconColor = gene != null ? gene.IconColor : Color.white,
				action = ChoosePawn,
			};
		}

		private void ChoosePawn()
		{
			var options = new List<FloatMenuOption>();
			foreach (Pawn pawn in parent.Map.mapPawns.FreeColonistsSpawned)
			{
				if (pawn.genes != null && pawn.genes.Xenogenes.Count > 0)
				{
					Pawn p = pawn;
					options.Add(new FloatMenuOption(pawn.LabelShortCap, () => ChooseGene(p), pawn, Color.white));
				}
			}
			if (target != null)
			{
				options.Add(new FloatMenuOption("GM_CancelGeneRemoval".Translate(), () => { target = null; gene = null; }));
			}
			if (options.Count == 0)
			{
				options.Add(new FloatMenuOption("GM_NoXenogenes".Translate(), null));
			}
			Find.WindowStack.Add(new FloatMenu(options));
		}

		private void ChooseGene(Pawn pawn)
		{
			var options = new List<FloatMenuOption>();
			foreach (Gene g in pawn.genes.Xenogenes)
			{
				GeneDef def = g.def;
				options.Add(new FloatMenuOption(def.LabelCap, () => { target = pawn; gene = def; }, def.Icon, def.IconColor));
			}
			Find.WindowStack.Add(new FloatMenu(options));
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

	// ===== Hauling the chosen genepack into the pod =====

	public class WorkGiver_LoadGenepackIntoPod : WorkGiver_Scanner
	{
		public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForDef(GMDefOf.BiosculpterPod);
		public override PathEndMode PathEndMode => PathEndMode.InteractionCell;

		public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
		{
			var cycle = (t as ThingWithComps)?.GetComp<CompBiosculpterPod_ImplantGenepackCycle>();
			Genepack? pack = cycle?.wanted;
			if (cycle == null || pack == null || cycle.Loaded != null)
			{
				return false;
			}
			return pack.Spawned && pack.Map == t.Map && !pack.IsForbidden(pawn) && !t.IsForbidden(pawn)
				&& pawn.CanReserveAndReach(pack, PathEndMode.ClosestTouch, Danger.Deadly, 1, -1, null, forced)
				&& pawn.CanReach(t, PathEndMode.InteractionCell, Danger.Deadly);
		}

		public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
		{
			var cycle = ((ThingWithComps)t).GetComp<CompBiosculpterPod_ImplantGenepackCycle>();
			Job job = JobMaker.MakeJob(GMDefOf.GM_LoadGenepackIntoPod, cycle.wanted, t);
			job.count = 1;
			return job;
		}
	}

	public class JobDriver_LoadGenepackIntoPod : JobDriver
	{
		private const TargetIndex PackInd = TargetIndex.A;
		private const TargetIndex PodInd = TargetIndex.B;

		private CompBiosculpterPod_ImplantGenepackCycle? Cycle =>
			(job.GetTarget(PodInd).Thing as ThingWithComps)?.GetComp<CompBiosculpterPod_ImplantGenepackCycle>();

		public override bool TryMakePreToilReservations(bool errorOnFailed) =>
			pawn.Reserve(job.GetTarget(PackInd), job, 1, -1, null, errorOnFailed);

		protected override IEnumerable<Toil> MakeNewToils()
		{
			this.FailOnDestroyedOrNull(PodInd);
			this.FailOn(() => Cycle == null || Cycle.wanted != job.GetTarget(PackInd).Thing || Cycle.Loaded != null);
			yield return Toils_Goto.GotoThing(PackInd, PathEndMode.ClosestTouch, false)
				.FailOnDespawnedNullOrForbidden(PackInd)
				.FailOnSomeonePhysicallyInteracting(PackInd);
			yield return Toils_Haul.StartCarryThing(PackInd, false, true, false, true, false);
			yield return Toils_Goto.GotoThing(PodInd, PathEndMode.InteractionCell, false);
			yield return Toils_General.Wait(60, PodInd).WithProgressBarToilDelay(PodInd, false, -0.5f);
			Toil load = ToilMaker.MakeToil("LoadGenepackIntoPod");
			load.initAction = () =>
			{
				if (pawn.carryTracker.CarriedThing is Genepack pack && Cycle != null)
				{
					Cycle.Load(pack);
				}
			};
			load.defaultCompleteMode = ToilCompleteMode.Instant;
			yield return load;
		}
	}
}
