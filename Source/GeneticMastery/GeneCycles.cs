using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace GeneticMastery
{
	/// <summary>Properties for our own cycles. The vanilla base class has no public constructor.</summary>
	public class CompProperties_BiosculpterPod_GeneCycle : CompProperties_BiosculpterPod_BaseCycle
	{
		/// <summary>Length in gene cycles (the cycle length setting).</summary>
		public float lengthFactor = 1f;
	}

	/// <summary>
	/// Shared rules for the gene sculpter's own cycles (docs/DESIGN.md section 3): the pawn who starts one must follow
	/// Genetic Mastery (a setting). The DNA cost is checked and drained by <see cref="CompGeneSculpterPod"/>.
	/// </summary>
	public abstract class CompBiosculpterPod_GeneCycle : CompBiosculpterPod_Cycle
	{
		protected CompGeneSculpterPod Pod => ((Building_GeneSculpter)parent).Pod;

		/// <summary>DNA this pawn's cycle takes, 0 while nothing is chosen.</summary>
		public abstract int DnaCostFor(Pawn pawn);

		/// <summary>This cycle's entry in the pawn's own cycle menu, or null if pawns don't go in by themselves.</summary>
		public abstract FloatMenuOption? MenuOption(Pawn pawn);

		/// <summary>
		/// Why this cycle can't start (the DNA cost aside), or null. The hauler is whoever starts it: the biosculptee
		/// themselves, or the pawn carrying a prisoner in.
		/// </summary>
		public virtual string? CannotUseReason(Pawn hauler, Pawn biosculptee)
		{
			if (GeneticMasteryMod.Settings.requireMeme && (hauler.Ideo == null || !hauler.Ideo.HasMeme(GMDefOf.GM_GeneticMastery)))
			{
				return "GM_CycleNeedsMeme".Translate(GMDefOf.GM_GeneticMastery.label.Named("MEME"));
			}
			return biosculptee.genes == null ? "GM_CycleNoGenes".Translate() : null;
		}

		protected FloatMenuOption ChooserOption(string label, string? reason, Action open) =>
			reason != null
				? new FloatMenuOption(label.CapitalizeFirst() + ": " + reason, null)
				: new FloatMenuOption(label.CapitalizeFirst() + "...", open);

		/// <summary>
		/// Sends the pawn into this cycle with vanilla's enter job. It is given as an ordered job, which also ends a
		/// running one (such as the fetch job that calls this once the genepack is loaded).
		/// </summary>
		public bool TryOrderEnter(Pawn pawn)
		{
			string? reason = Pod.CanAcceptOnceCycleChosen(pawn)
				? Pod.CannotUseNowPawnCycleReason(pawn, this)
				: "GM_PodNotReady".Translate();
			if (reason != null)
			{
				Messages.Message(reason, parent, MessageTypeDefOf.RejectInput, false);
				return false;
			}
			Pod.PrepareCycleJob(pawn, pawn, this, Pod.EnterBiosculpterJob());
			return true;
		}
	}

	/// <summary>
	/// A gene cycle that uses up an item (a genepack or a xenogerm). The pawn fetches it, loads it and climbs in
	/// (<see cref="JobDriver_ImplantGenepack"/>). An interrupted cycle leaves the item inside: it can be used again or
	/// ejected, and drops out with the building.
	/// </summary>
	public abstract class CompBiosculpterPod_ItemCycle : CompBiosculpterPod_GeneCycle, IThingHolder
	{
		protected ThingOwner<Thing> holder;

		protected CompBiosculpterPod_ItemCycle()
		{
			holder = new ThingOwner<Thing>(this, true, LookMode.Deep, true);
		}

		public Thing? LoadedThing => holder.Count > 0 ? holder[0] : null;

		public abstract bool Accepts(Thing thing);
		protected abstract string HolderSaveKey { get; }
		protected abstract string EjectLabelKey { get; }

		public ThingOwner GetDirectlyHeldThings() => holder;
		public void GetChildHolders(List<IThingHolder> outChildren) =>
			ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, GetDirectlyHeldThings());

		public void Load(Thing item) => holder.TryAddOrTransfer(item, false);

		/// <summary>The shared rules, without the ones about the loaded item.</summary>
		protected string? PawnReason(Pawn hauler, Pawn biosculptee) => base.CannotUseReason(hauler, biosculptee);

		/// <summary>Sends the pawn to fetch the item (from the ground, or out of the gene bank) and climb in with it.</summary>
		protected void OrderFetch(Pawn pawn, Thing item, Thing? bank)
		{
			Job job = JobMaker.MakeJob(GMDefOf.GM_ImplantGenepack, item, parent, bank);
			job.count = 1;
			pawn.jobs.TryTakeOrderedJob(job, JobTag.Misc, false);
		}

		private void DropLoaded(IntVec3 cell, Map? map)
		{
			if (map != null && holder.Count > 0)
			{
				holder.TryDropAll(cell, map, ThingPlaceMode.Near, null, null, true);
			}
		}

		// ===== The loaded item =====

		public override string? CompInspectStringExtra() =>
			LoadedThing is { } item ? "GM_LoadedGenepack".Translate(item.LabelCap).Resolve() : null;

		public override IEnumerable<Gizmo> CompGetGizmosExtra()
		{
			if (LoadedThing is not { } item || parent.Faction != Faction.OfPlayer || Pod.State == BiosculpterPodState.Occupied)
			{
				yield break;
			}
			yield return new Command_Action
			{
				defaultLabel = EjectLabelKey.Translate(),
				defaultDesc = "GM_EjectGenepackDesc".Translate(item.LabelCap),
				icon = item.def.uiIcon,
				action = () => DropLoaded(parent.InteractionCell, parent.Map),
			};
		}

		public override void PostDestroy(DestroyMode mode, Map previousMap)
		{
			base.PostDestroy(mode, previousMap);
			DropLoaded(parent.Position, previousMap);
		}

		public override void PostDeSpawn(Map map, DestroyMode mode)
		{
			base.PostDeSpawn(map, mode);
			// Uninstalled (minified): drop the item rather than carry it along hidden.
			if (mode != DestroyMode.Vanish)
			{
				DropLoaded(parent.Position, map);
			}
		}

		public override void PostExposeData()
		{
			base.PostExposeData();
			Scribe_Deep.Look(ref holder, HolderSaveKey, this);
			if (Scribe.mode == LoadSaveMode.PostLoadInit && holder == null)
			{
				holder = new ThingOwner<Thing>(this, true, LookMode.Deep, true);
			}
		}
	}

	/// <summary>
	/// Adds the genes of a genepack to the occupant as xenogenes, next to the ones they have. The genepack is used up.
	/// </summary>
	public class CompBiosculpterPod_ImplantGenepackCycle : CompBiosculpterPod_ItemCycle
	{
		public Genepack? Loaded => LoadedThing as Genepack;

		public override bool Accepts(Thing thing) => thing is Genepack;
		protected override string HolderSaveKey => "gmGenepack";
		protected override string EjectLabelKey => "GM_EjectGenepack";

		// ===== Rules and cost =====

		private static List<GeneDef> NewGenes(Pawn pawn, Genepack pack) =>
			pack.GeneSet.GenesListForReading.Where(g => !pawn.genes.HasXenogene(g)).ToList();

		/// <summary>Counts as one day of work on the pawn's total complexity after the implant.</summary>
		public static int ImplantCost(Pawn pawn, Genepack pack) =>
			GeneSculpting.Price(GeneSculpting.Complexity(pawn) + NewGenes(pawn, pack).Sum(g => g.biostatCpx), 1f);

		public override int DnaCostFor(Pawn pawn) => Loaded is { } pack && pawn.genes != null ? ImplantCost(pawn, pack) : 0;

		private static string? GenepackReason(Pawn pawn, Genepack pack)
		{
			List<GeneDef> genes = NewGenes(pawn, pack);
			if (genes.Count == 0)
			{
				return "GM_AlreadyHasGenes".Translate();
			}
			int after = GeneSculpting.Metabolism(pawn) + genes.Sum(g => g.biostatMet);
			return after < GeneTuning.BiostatRange.min
				? "GM_MetabolismTooLow".Translate(after, GeneTuning.BiostatRange.min)
				: null;
		}

		public override string? CannotUseReason(Pawn hauler, Pawn biosculptee) =>
			PawnReason(hauler, biosculptee)
			?? (Loaded is { } pack ? GenepackReason(biosculptee, pack) : "GM_NoGenepackLoaded".Translate());

		// ===== Choosing a genepack =====

		public override FloatMenuOption? MenuOption(Pawn pawn) =>
			ChooserOption(Props.label, PawnReason(pawn, pawn), () => ChooseGenepack(pawn));

		/// <summary>Genepacks the pawn could use: already loaded, on the ground, or in a gene bank (then also the bank).</summary>
		private IEnumerable<(Genepack pack, Thing? bank)> AvailableGenepacks(Pawn pawn)
		{
			if (Loaded is { } loaded)
			{
				yield return (loaded, null);
				yield break;
			}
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
				int cost = ImplantCost(pawn, pack);
				string where = pack == Loaded ? "GM_InSculpter".Translate() : bank != null ? "GM_InGeneBank".Translate() : "";
				string label = pack.LabelCap + (where.NullOrEmpty() ? "" : " (" + where + ")") + " - " + Pod.Tank.CostLabel(cost);
				string? reason = GenepackReason(pawn, pack) ?? Pod.Tank.StartReason(cost);
				if (reason != null)
				{
					options.Add(new FloatMenuOption(label + ": " + reason, null, pack, Color.white));
					continue;
				}
				Genepack p = pack;
				Thing? b = bank;
				options.Add(new FloatMenuOption(label, () => OrderImplant(pawn, p, b), pack, Color.white));
			}
			if (options.Count == 0)
			{
				options.Add(new FloatMenuOption("GM_NoGenepacksAvailable".Translate(), null));
			}
			Find.WindowStack.Add(new FloatMenu(options));
		}

		private void OrderImplant(Pawn pawn, Genepack pack, Thing? bank)
		{
			if (pack == Loaded)
			{
				TryOrderEnter(pawn);
				return;
			}
			OrderFetch(pawn, pack, bank);
		}

		public override void CycleCompleted(Pawn occupant)
		{
			if (Loaded is not { } pack || occupant.genes == null)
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
	}

	/// <summary>
	/// Removes one chosen gene, a xenogene or a germline gene (endogene), for as much DNA as the cum it takes to fabricate
	/// it. <see cref="germline"/> says which list the gene is taken from, since a pawn can have the same gene in both.
	/// </summary>
	public class CompBiosculpterPod_RemoveGeneCycle : CompBiosculpterPod_GeneCycle
	{
		public Pawn? target;
		public GeneDef? gene;
		public bool germline;

		private static List<Gene> GenesOf(Pawn pawn, bool germline) => germline ? pawn.genes.Endogenes : pawn.genes.Xenogenes;

		public override int DnaCostFor(Pawn pawn) => gene != null ? GeneFabrication.RemovalCost(gene) : 0;

		public override string? CannotUseReason(Pawn hauler, Pawn biosculptee)
		{
			string? reason = base.CannotUseReason(hauler, biosculptee);
			if (reason != null)
			{
				return reason;
			}
			if (target == null || gene == null)
			{
				return "GM_NoGeneChosen".Translate();
			}
			if (biosculptee != target)
			{
				return "GM_GeneRemovalOtherPawn".Translate(target.Named("PAWN"));
			}
			return GenesOf(biosculptee, germline).Any(g => g.def == gene) ? null : "GM_NoSuchGene".Translate(gene.label);
		}

		public override FloatMenuOption? MenuOption(Pawn pawn)
		{
			string? reason = base.CannotUseReason(pawn, pawn);
			if (reason == null && pawn.genes.Xenogenes.Count == 0 && pawn.genes.Endogenes.Count == 0)
			{
				reason = "GM_NoGenes".Translate();
			}
			return ChooserOption(Props.label, reason, () => ChooseGene(pawn));
		}

		/// <summary>The pawn's xenogenes, then their germline genes, priced and marked.</summary>
		private void ChooseGene(Pawn pawn)
		{
			var options = new List<FloatMenuOption>();
			foreach (bool fromGermline in new[] { false, true })
			{
				foreach (Gene g in GenesOf(pawn, fromGermline))
				{
					GeneDef def = g.def;
					int cost = GeneFabrication.RemovalCost(def);
					string label = def.LabelCap + " (" + KindLabel(fromGermline) + ") - " + Pod.Tank.CostLabel(cost);
					string? reason = Pod.Tank.StartReason(cost);
					options.Add(reason != null
						? new FloatMenuOption(label + ": " + reason, null, def.Icon, def.IconColor)
						: new FloatMenuOption(label, () => OrderRemoval(pawn, def, fromGermline), def.Icon, def.IconColor));
				}
			}
			Find.WindowStack.Add(new FloatMenu(options));
		}

		private static string KindLabel(bool germline) => (germline ? "GM_GeneKindGermline" : "GM_GeneKindXenogene").Translate();

		private void OrderRemoval(Pawn pawn, GeneDef def, bool fromGermline)
		{
			target = pawn;
			gene = def;
			germline = fromGermline;
			if (!TryOrderEnter(pawn))
			{
				Clear();
			}
		}

		private void Clear()
		{
			target = null;
			gene = null;
			germline = false;
		}

		public override void CycleCompleted(Pawn occupant)
		{
			GeneDef? def = gene;
			bool fromGermline = germline;
			Clear();
			if (def == null || occupant.genes == null)
			{
				return;
			}
			Gene? found = GenesOf(occupant, fromGermline).FirstOrDefault(g => g.def == def);
			if (found != null)
			{
				occupant.genes.RemoveGene(found);
				Messages.Message("GM_GeneRemoved".Translate(occupant.Named("PAWN"), def.label, KindLabel(fromGermline)),
					occupant, MessageTypeDefOf.PositiveEvent);
			}
		}

		public override void PostExposeData()
		{
			base.PostExposeData();
			Scribe_References.Look(ref target, "gmRemoveTarget");
			Scribe_Defs.Look(ref gene, "gmRemoveGene");
			Scribe_Values.Look(ref germline, "gmRemoveGermline");
		}
	}

	/// <summary>
	/// Takes all the DNA out of an adult prisoner, killing them, and puts it in the tank. The only way to put someone else
	/// into the gene sculpter: right-click the prisoner (<see cref="FloatMenuOptionProvider_ExtractDna"/>).
	/// </summary>
	public class CompBiosculpterPod_ExtractDnaCycle : CompBiosculpterPod_GeneCycle
	{
		public override int DnaCostFor(Pawn pawn) => 0;

		public int TankRoom => Mathf.Max(0, Mathf.FloorToInt(Pod.Tank.Props.fuelCapacity - Pod.Tank.Fuel));

		public override FloatMenuOption? MenuOption(Pawn pawn) => null;

		public override string? CannotUseReason(Pawn hauler, Pawn biosculptee)
		{
			if (!biosculptee.IsPrisonerOfColony)
			{
				return "GM_ExtractPrisonersOnly".Translate();
			}
			if (!biosculptee.ageTracker.Adult)
			{
				return "GM_ExtractAdultsOnly".Translate();
			}
			// "Genes regrowing", after an implanted xenogerm or a vanilla gene extraction: nothing stable to take yet.
			Hediff? regrowing = biosculptee.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.XenogermReplicating);
			if (regrowing != null)
			{
				int ticks = regrowing.TryGetComp<HediffComp_Disappears>()?.ticksToDisappear ?? 0;
				return ticks > 0
					? "GM_ExtractRegrowing".Translate(ticks.ToStringTicksToPeriod())
					: "GM_ExtractRegrowingNoTime".Translate();
			}
			return base.CannotUseReason(hauler, biosculptee);
		}

		public void Order(Pawn hauler, Pawn prisoner)
		{
			string? reason = Pod.CanAcceptOnceCycleChosen(prisoner)
				? Pod.CannotUseNowPawnCycleReason(hauler, prisoner, this)
				: "GM_PodNotReady".Translate();
			if (reason != null)
			{
				Messages.Message(reason, parent, MessageTypeDefOf.RejectInput, false);
				return;
			}
			Pod.PrepareCycleJob(hauler, prisoner, this, Pod.MakeCarryToBiosculpterJob(prisoner));
		}

		/// <summary>
		/// The end of the cycle, called by the pod in place of vanilla's ending, which feeds and rests the occupant and
		/// would trip over a dead one. The victim is put outside first, so the corpse lands on the floor.
		/// </summary>
		public void Extract(Pawn victim)
		{
			int dna = GeneSculpting.ExtractionYield(victim);
			Pod.EjectContents(false, true);
			victim.forceNoDeathNotification = true;
			victim.Kill(null);
			victim.forceNoDeathNotification = false;
			ThoughtUtility.GiveThoughtsForPawnExecuted(victim, null, PawnExecutionKind.OrganHarvesting);
			Pod.Tank.Refuel(dna);
			Messages.Message("GM_DnaExtracted".Translate(victim.Named("PAWN"), dna), new LookTargets(parent), MessageTypeDefOf.NeutralEvent);
		}

		// Never reached: the pod calls Extract just before vanilla would end the cycle.
		public override void CycleCompleted(Pawn occupant)
		{
		}
	}

	/// <summary>Right-click a prisoner with a colonist selected: "Extract DNA (+N, kills them)" in the nearest free gene sculpter.</summary>
	public class FloatMenuOptionProvider_ExtractDna : FloatMenuOptionProvider
	{
		protected override bool Drafted => true;
		protected override bool Undrafted => true;
		protected override bool Multiselect => false;
		protected override bool RequiresManipulation => true;

		protected override bool AppliesInt(FloatMenuContext context) => context.FirstSelectedPawn.IsColonistPlayerControlled;

		public override IEnumerable<FloatMenuOption> GetOptionsFor(Pawn clickedPawn, FloatMenuContext context)
		{
			Pawn hauler = context.FirstSelectedPawn;
			if (!clickedPawn.IsPrisonerOfColony || clickedPawn.IsQuestLodger() || clickedPawn.GetExtraHostFaction() != null
				|| PrisonBreakUtility.IsPrisonBreaking(clickedPawn))
			{
				yield break;
			}
			List<Building> sculpters = hauler.Map.listerBuildings.AllBuildingsColonistOfDef(GMDefOf.GM_GeneSculpter);
			if (sculpters.Count == 0)
			{
				yield break;
			}
			string label = "GM_ExtractOption".Translate(GeneSculpting.ExtractionYield(clickedPawn));
			CompBiosculpterPod_ExtractDnaCycle? cycle = sculpters
				.Where(s => s is Building_GeneSculpter g && g.Pod.CanAcceptOnceCycleChosen(clickedPawn)
					&& hauler.CanReserveAndReach(s, PathEndMode.InteractionCell, Danger.Deadly))
				.OrderBy(s => s.Position.DistanceToSquared(clickedPawn.Position))
				.FirstOrDefault()?.GetComp<CompBiosculpterPod_ExtractDnaCycle>();
			string? reason = cycle == null
				? "GM_NoFreeSculpter".Translate()
				: cycle.CannotUseReason(hauler, clickedPawn)
					?? (hauler.CanReserveAndReach(clickedPawn, PathEndMode.OnCell, Danger.Deadly, 1, -1, null, true)
						? null : (string)"NoPath".Translate().CapitalizeFirst());
			if (reason != null)
			{
				yield return new FloatMenuOption(label + ": " + reason, null, revalidateClickTarget: clickedPawn);
				yield break;
			}
			yield return FloatMenuUtility.DecoratePrioritizedTask(new FloatMenuOption(label, () =>
				Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
					"GM_ExtractConfirm".Translate(clickedPawn.Named("PAWN"), GeneSculpting.ExtractionYield(clickedPawn),
						cycle!.TankRoom),
					() => cycle!.Order(hauler, clickedPawn), true)), revalidateClickTarget: clickedPawn), hauler, clickedPawn);
		}
	}

	/// <summary>
	/// Fetch the genepack or xenogerm in A (from the ground, or from the gene bank in C), carry it to the gene sculpter in B, load it,
	/// and enter the implant cycle with vanilla's enter job.
	/// </summary>
	public class JobDriver_ImplantGenepack : JobDriver
	{
		private const TargetIndex PackInd = TargetIndex.A;
		private const TargetIndex SculpterInd = TargetIndex.B;
		private const TargetIndex BankInd = TargetIndex.C;

		private Building_GeneSculpter? Sculpter => job.GetTarget(SculpterInd).Thing as Building_GeneSculpter;

		public override bool TryMakePreToilReservations(bool errorOnFailed)
		{
			if (!pawn.Reserve(job.GetTarget(SculpterInd), job, 1, -1, null, errorOnFailed))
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
			this.FailOnDestroyedOrNull(SculpterInd);
			this.FailOn(() => Sculpter == null || !Sculpter.Pod.CanAcceptOnceCycleChosen(pawn));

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

			yield return Toils_Goto.GotoThing(SculpterInd, PathEndMode.InteractionCell, false);
			yield return Toils_General.Wait(60, SculpterInd).WithProgressBarToilDelay(SculpterInd, false, -0.5f);
			Toil enter = ToilMaker.MakeToil("LoadGenepackAndEnter");
			enter.initAction = () =>
			{
				Thing? carried = pawn.carryTracker.CarriedThing;
				CompBiosculpterPod_ItemCycle? cycle = carried == null ? null
					: Sculpter?.AllComps.OfType<CompBiosculpterPod_ItemCycle>().FirstOrDefault(c => c.Accepts(carried));
				if (carried == null || cycle == null || cycle.LoadedThing != null)
				{
					EndJobWith(JobCondition.Incompletable);
					return;
				}
				string label = carried.LabelShort;
				cycle.Load(carried);
				// If the pawn can't go in now, the item stays inside, to use or eject.
				if (!cycle.TryOrderEnter(pawn))
				{
					Messages.Message("GM_CouldNotEnterPod".Translate(pawn.Named("PAWN"), label), Sculpter, MessageTypeDefOf.RejectInput, false);
				}
			};
			enter.defaultCompleteMode = ToilCompleteMode.Instant;
			yield return enter;
		}
	}
}
