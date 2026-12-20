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
	/// Genetic Mastery meme may use them (or put someone else in). Implants add xenogenes; removal takes a xenogene or a germline gene. They are started
	/// by right-clicking the pod with a pawn selected, or a prisoner/slave/downed pawn (FloatMenuOptionProvider_Biosculpt),
	/// and picking a genepack, xenogerm or gene. Their cum comes from the pod's cum tank
	/// (a vanilla CompRefuelable that haulers fill) and is taken when the pawn enters the pod.
	/// </summary>
	public abstract class CompBiosculpterPod_GeneCycle : CompBiosculpterPod_Cycle
	{
		protected CompBiosculpterPod Pod => parent.GetComp<CompBiosculpterPod>();

		/// <summary>The pod's cum tank (see <see cref="CumTank"/>).</summary>
		public CompRefuelable? Tank => CumTank.Of(parent);

		/// <summary>Cum this pawn's cycle takes from the tank, or null while nothing is chosen.</summary>
		public abstract int? CumCostFor(Pawn pawn);

		/// <summary>Why the tank can't pay this cost, or null.</summary>
		protected string? TankReason(int cost) => CumTank.TooLowReason(parent, cost);

		/// <summary>Takes the cost from the tank. Called when the pawn enters the pod.</summary>
		public void PayFromTank(int cost) => CumTank.Pay(parent, cost);

		/// <summary>
		/// Sends the biosculptee into this cycle with vanilla's jobs: they walk in themselves (hauler == biosculptee),
		/// or the hauler carries them in. PrepareCycleJob gives the job as an ordered job, which also ends a running job
		/// (such as the fetch job that calls this once the item is loaded).
		/// </summary>
		public bool TryOrderVanillaEnter(Pawn hauler, Pawn biosculptee)
		{
			CompBiosculpterPod pod = Pod;
			string? reason = pod.CanAcceptOnceCycleChosen(biosculptee)
				? pod.CannotUseNowPawnCycleReason(hauler, biosculptee, this, true)
				: "GM_PodNotReady".Translate();
			if (reason != null)
			{
				Messages.Message(reason, parent, MessageTypeDefOf.RejectInput, false);
				return false;
			}
			Job job = hauler == biosculptee ? pod.EnterBiosculpterJob() : pod.MakeCarryToBiosculpterJob(biosculptee);
			pod.PrepareCycleJob(hauler, biosculptee, this, job);
			return true;
		}

		/// <summary>Why the cycle can't start at all right now, or null.</summary>
		public virtual string? CannotUseReason() => null;

		/// <summary>Why the hauler can't put this biosculptee in the cycle (the same pawn when they walk in), or null.</summary>
		public virtual string? CannotUseReason(Pawn hauler, Pawn biosculptee)
		{
			string? reason = PawnReason(hauler, biosculptee);
			if (reason != null)
			{
				return reason;
			}
			int? cost = CumCostFor(biosculptee);
			return cost.HasValue ? TankReason(cost.Value) : null;
		}

		/// <summary>
		/// The meme and gene checks only. The meme counts for the hauler: whoever puts a pawn in (themselves, or a
		/// prisoner they carry) must follow Genetic Mastery; the biosculptee needs genes.
		/// </summary>
		protected static string? PawnReason(Pawn hauler, Pawn biosculptee)
		{
			if (GeneticMasteryMod.Settings.requireMeme && (hauler.Ideo == null || !hauler.Ideo.HasMeme(GMDefOf.GM_GeneticMastery)))
			{
				return "GM_CycleNeedsMeme".Translate(GMDefOf.GM_GeneticMastery.label.Named("MEME"));
			}
			return biosculptee.genes == null ? "GM_CycleNoGenes".Translate() : null;
		}

		protected static string? PawnReason(Pawn pawn) => PawnReason(pawn, pawn);

		/// <summary>How menus name the cycle, e.g. "gene implant (genepack)".</summary>
		protected virtual string MenuLabel => Props.label;

		/// <summary>The pod's own entry that opens this cycle's picker, e.g. "Gene implant (genepack)...".</summary>
		protected FloatMenuOption ChooserOption(System.Action open) =>
			new FloatMenuOption("GM_CycleChooseOption".Translate(MenuLabel.CapitalizeFirst()), open);

		/// <summary>
		/// This cycle's entry in the menu of a pawn being put in by someone else (<see cref="FloatMenuOptionProvider_Biosculpt"/>),
		/// or null for the plain "Biosculpt: cycle" entry (fine once nothing needs choosing).
		/// </summary>
		public virtual FloatMenuOption? ForcedOption(Pawn hauler, Pawn biosculptee) => null;

		/// <summary>The forced menu's entry that opens this cycle's picker, or a greyed-out one with the reason.</summary>
		protected FloatMenuOption ForcedChooserOption(Pawn hauler, Pawn biosculptee, string? reason, System.Action open) =>
			reason != null
				? FloatMenuOptionProvider_Biosculpt.DisabledOption(MenuLabel, reason, biosculptee)
				: FloatMenuOptionProvider_Biosculpt.Option("GM_BiosculptChooseOption".Translate(MenuLabel.CapitalizeFirst()), open, hauler, biosculptee);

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
			new FloatMenuOption(MenuLabel.CapitalizeFirst() + ": " + reason, null) { Disabled = true };

		/// <summary>Total complexity of the pawn's active genes (endogenes and xenogenes).</summary>
		protected static int Complexity(Pawn pawn) =>
			pawn.genes.GenesListForReading.Where(g => !g.Overridden).Sum(g => g.def.biostatCpx);

		/// <summary>Total metabolism of the pawn's active genes.</summary>
		protected static int Metabolism(Pawn pawn) =>
			pawn.genes.GenesListForReading.Where(g => !g.Overridden).Sum(g => g.def.biostatMet);
	}

	/// <summary>
	/// A gene cycle that works on an item the pawn brings along (a genepack or a xenogerm): the pawn fetches it
	/// (<see cref="JobDriver_ImplantGenepack"/>), loads it into the pod and climbs in. The item waits in the pod until the
	/// cycle ends; it can be ejected while the pod is free, and drops out if the pod is destroyed or uninstalled.
	/// </summary>
	public abstract class CompBiosculpterPod_ItemCycle : CompBiosculpterPod_GeneCycle, IThingHolder
	{
		protected ThingOwner<Thing> holder;

		protected CompBiosculpterPod_ItemCycle()
		{
			holder = new ThingOwner<Thing>(this, true, LookMode.Deep, true);
		}

		protected Thing? LoadedThing => holder.Count > 0 ? holder[0] : null;

		/// <summary>Whether this cycle takes this item.</summary>
		public abstract bool Accepts(Thing thing);

		/// <summary>Save key of the held item. Fixed per cycle: changing it loses items in existing saves.</summary>
		protected abstract string HolderSaveKey { get; }

		/// <summary>Translation keys of the eject button's label and description ({0} = the item).</summary>
		protected abstract string EjectLabelKey { get; }
		protected abstract string EjectDescKey { get; }

		public ThingOwner GetDirectlyHeldThings() => holder;
		public void GetChildHolders(List<IThingHolder> outChildren) =>
			ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, GetDirectlyHeldThings());

		public void Load(Thing item) => holder.TryAddOrTransfer(item, false);

		private void Eject()
		{
			if (parent.Spawned)
			{
				holder.TryDropAll(parent.InteractionCell, parent.Map, ThingPlaceMode.Near, null, null, true);
			}
		}

		public override string Description(Pawn tunedFor)
		{
			string text = base.Description(tunedFor);
			Thing? item = LoadedThing;
			if (item != null)
			{
				text += "\n\n" + "GM_LoadedGenepack".Translate(item.LabelCap);
			}
			return text;
		}

		public override IEnumerable<Gizmo> CompGetGizmosExtra()
		{
			Thing? item = LoadedThing;
			if (item == null || parent.Faction != Faction.OfPlayer || Pod.State == BiosculpterPodState.Occupied)
			{
				yield break;
			}
			yield return new Command_Action
			{
				defaultLabel = EjectLabelKey.Translate(),
				defaultDesc = EjectDescKey.Translate(item.LabelCap),
				icon = item.def.uiIcon,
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
			// Uninstalled (minified): drop the item rather than carry it along hidden.
			if (mode != DestroyMode.Vanish && map != null && holder.Count > 0)
			{
				holder.TryDropAll(parent.Position, map, ThingPlaceMode.Near, null, null, true);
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
	/// Adds the genes of a genepack to the occupant as xenogenes, next to the ones they have. The genepack is used up,
	/// and the tank pays 10 cum x the pawn's total complexity after the implant. The pawn fetches the genepack (from
	/// the ground or a gene bank), loads it and climbs in.
	/// </summary>
	public class CompBiosculpterPod_ImplantGenepackCycle : CompBiosculpterPod_ItemCycle
	{
		private static int ImplantCumPerPoint => GeneticMasteryMod.Settings.implantCumPerPoint;

		public Genepack? Loaded => LoadedThing as Genepack;

		public override bool Accepts(Thing thing) => thing is Genepack;
		protected override string HolderSaveKey => "gmGenepack";
		protected override string EjectLabelKey => "GM_EjectGenepack";
		protected override string EjectDescKey => "GM_EjectGenepackDesc";

		private static List<GeneDef> NewGenes(Pawn pawn, Genepack pack) =>
			pack.GeneSet.GenesListForReading.Where(g => !pawn.genes.HasXenogene(g)).ToList();

		/// <summary>10 cum x the pawn's total complexity after the implant (metabolism not counted), at least 10.</summary>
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

		public override string? CannotUseReason(Pawn hauler, Pawn biosculptee)
		{
			string? reason = PawnReason(hauler, biosculptee);
			Genepack? pack = Loaded;
			return reason ?? (pack != null ? GenepackReason(biosculptee, pack) : null);
		}

		protected override string MenuLabel => "GM_GenepackCycleMenuLabel".Translate(Props.label);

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
			yield return ChooserOption(() => ChooseGenepack(selPawn, selPawn));
		}

		// A genepack already in the pod (an interrupted cycle) needs no picker: the plain carry-in entry uses it.
		public override FloatMenuOption? ForcedOption(Pawn hauler, Pawn biosculptee) =>
			Loaded != null ? null
				: ForcedChooserOption(hauler, biosculptee, PawnReason(hauler, biosculptee), () => ChooseGenepack(hauler, biosculptee));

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

		/// <summary>Genepacks the hauler can fetch, priced and checked for the biosculptee.</summary>
		private void ChooseGenepack(Pawn hauler, Pawn biosculptee)
		{
			var options = new List<FloatMenuOption>();
			foreach ((Genepack pack, Thing? bank) in AvailableGenepacks(hauler))
			{
				string label = pack.LabelCap + (bank != null ? " (" + "GM_InGeneBank".Translate() + ")" : "")
					+ " - " + "GM_FabricationCost".Translate(ImplantCost(biosculptee, pack));
				string? reason = GenepackReason(biosculptee, pack);
				if (reason != null)
				{
					options.Add(new FloatMenuOption(label + ": " + reason, null, pack, Color.white) { Disabled = true });
					continue;
				}
				Genepack p = pack;
				Thing? b = bank;
				options.Add(new FloatMenuOption(label, () => OrderImplant(hauler, biosculptee, p, b), pack, Color.white));
			}
			if (options.Count == 0)
			{
				options.Add(new FloatMenuOption("GM_NoGenepacksAvailable".Translate(), null) { Disabled = true });
			}
			Find.WindowStack.Add(new FloatMenu(options));
		}

		private void OrderImplant(Pawn hauler, Pawn biosculptee, Genepack pack, Thing? bank)
		{
			Job job = JobMaker.MakeJob(GMDefOf.GM_ImplantGenepack, pack, parent, bank);
			job.count = 1;
			JobDriver_ImplantGenepack.SetBiosculptee(job, hauler, biosculptee);
			hauler.jobs.TryTakeOrderedJob(job, JobTag.Misc, false);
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
	}

	/// <summary>Properties of the xenogerm cycle: its own length setting (days), not the gene cycles' hours.</summary>
	public class CompProperties_BiosculpterPod_XenogermCycle : CompProperties_BiosculpterPod_GeneCycle
	{
	}

	/// <summary>
	/// Implants a xenogerm the way vanilla surgery does (<see cref="GeneUtility.ImplantXenogermItem"/>: the xenotype and
	/// all xenogenes are replaced, genes regrowing), but in the pod, with nobody else needed and no xenogermination coma:
	/// the pawn spends the time in the pod instead. Base length = vanilla's average coma (2 days, a setting); the pod's
	/// speed rules and cum rush apply. No cum or medicine cost: the xenogerm already cost its genepacks.
	/// Ordered from the xenogerm's right-click menu (<see cref="FloatMenuOptionProvider_XenogermInPod"/>) or the pod's.
	/// </summary>
	public class CompBiosculpterPod_ImplantXenogermCycle : CompBiosculpterPod_ItemCycle
	{
		public Xenogerm? Loaded => LoadedThing as Xenogerm;

		public override bool Accepts(Thing thing) => thing is Xenogerm;
		protected override string HolderSaveKey => "gmXenogerm";
		protected override string EjectLabelKey => "GM_EjectXenogerm";
		protected override string EjectDescKey => "GM_EjectGenepackDesc";

		public override int? CumCostFor(Pawn pawn) => null;

		public override string? CannotUseReason() => Loaded != null ? null : "GM_NoXenogermLoaded".Translate();

		public override string? CannotUseReason(Pawn hauler, Pawn biosculptee) => PawnReason(hauler, biosculptee);

		/// <summary>Why this pawn can't be sent here with a new xenogerm now, or null.</summary>
		public string? OrderReason(Pawn pawn) =>
			PawnReason(pawn) ?? PodReason(pawn) ?? (LoadedThing != null ? "GM_PodHoldsItem".Translate(LoadedThing.LabelCap) : null);

		/// <summary>How long this pawn's cycle takes in this pod, in ticks, with the pod's speed rules (before rushes).</summary>
		public int CycleTicksFor(Pawn pawn) =>
			Mathf.RoundToInt(Props.durationDays * GenDate.TicksPerDay / Pod.GetCycleSpeedFactorForPawn(pawn));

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
			yield return ChooserOption(() => ChooseXenogerm(selPawn, selPawn));
		}

		// A xenogerm already in the pod (an interrupted cycle) needs no picker: the plain carry-in entry uses it.
		public override FloatMenuOption? ForcedOption(Pawn hauler, Pawn biosculptee) =>
			Loaded != null ? null
				: ForcedChooserOption(hauler, biosculptee, PawnReason(hauler, biosculptee), () => ChooseXenogerm(hauler, biosculptee));

		/// <summary>Xenogerms the hauler can fetch for the biosculptee.</summary>
		private void ChooseXenogerm(Pawn hauler, Pawn biosculptee)
		{
			var options = new List<FloatMenuOption>();
			foreach (Thing thing in parent.Map.listerThings.ThingsOfDef(ThingDefOf.Xenogerm))
			{
				if (thing is Xenogerm germ && !germ.IsForbidden(hauler)
					&& hauler.CanReserveAndReach(germ, PathEndMode.ClosestTouch, Danger.Deadly))
				{
					options.Add(new FloatMenuOption(germ.LabelCap, () => ConfirmAndOrder(hauler, biosculptee, germ), germ, Color.white));
				}
			}
			if (options.Count == 0)
			{
				options.Add(new FloatMenuOption("GM_NoXenogermsAvailable".Translate(), null) { Disabled = true });
			}
			Find.WindowStack.Add(new FloatMenu(options));
		}

		/// <summary>Vanilla's implant warning (xenogenes overwritten, new metabolism), then the order.</summary>
		public void ConfirmAndOrder(Pawn pawn, Xenogerm germ) => ConfirmAndOrder(pawn, pawn, germ);

		/// <summary>The same for a biosculptee the hauler carries in (or the hauler themselves).</summary>
		public void ConfirmAndOrder(Pawn hauler, Pawn pawn, Xenogerm germ)
		{
			string duration = CycleTicksFor(pawn).ToStringTicksToPeriod();
			TaggedString text = hauler == pawn
				? "GM_ImplantXenogermConfirm".Translate(pawn.Named("PAWN"), germ.LabelCap.Named("XENOGERM"), duration.Named("DURATION"))
				: "GM_ImplantXenogermConfirmForced".Translate(hauler.Named("HAULER"), pawn.Named("PAWN"),
					germ.LabelCap.Named("XENOGERM"), duration.Named("DURATION"));
			if (pawn.genes.Xenogenes.Any())
			{
				text += "\n\n" + "ImplantXenogermWarningOverwriteXenogenes".Translate(pawn.Named("PAWN"),
					pawn.genes.XenotypeLabelCap.Named("XENOTYPE"),
					pawn.genes.Xenogenes.Select(g => g.LabelCap).ToLineList("  - ").Named("XENOGENES"));
			}
			int met = GeneUtility.MetabolismAfterImplanting(pawn, germ.GeneSet);
			text += "\n\n" + "ImplantXenogermWarningNewMetabolism".Translate(pawn.Named("PAWN"), met.Named("MET"),
				GeneTuning.MetabolismToFoodConsumptionFactorCurve.Evaluate(met).ToStringPercent().Named("CONSUMPTION"));
			text += "\n\n" + "WouldYouLikeToContinue".Translate();
			Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(text, () => OrderImplant(hauler, pawn, germ), true));
		}

		private void OrderImplant(Pawn hauler, Pawn biosculptee, Xenogerm germ)
		{
			CancelSurgeryBills(germ);
			Job job = JobMaker.MakeJob(GMDefOf.GM_ImplantXenogerm, germ, parent);
			job.count = 1;
			JobDriver_ImplantGenepack.SetBiosculptee(job, hauler, biosculptee);
			hauler.jobs.TryTakeOrderedJob(job, JobTag.Misc, false);
		}

		/// <summary>A vanilla implant surgery planned with this xenogerm would find it gone: cancel it.</summary>
		private static void CancelSurgeryBills(Xenogerm germ)
		{
			if (germ.MapHeld == null)
			{
				return;
			}
			foreach (Pawn p in germ.MapHeld.mapPawns.AllPawnsSpawned)
			{
				Bill? bill = p.BillStack?.Bills.FirstOrDefault(b => b.xenogerm == germ);
				if (bill != null)
				{
					p.BillStack!.Delete(bill);
				}
			}
		}

		public override void CycleCompleted(Pawn occupant)
		{
			Xenogerm? germ = Loaded;
			if (germ == null || occupant.genes == null)
			{
				return;
			}
			GeneUtility.ImplantXenogermItem(occupant, germ);
			string label = germ.LabelCap;
			holder.ClearAndDestroyContents();
			Messages.Message("GM_XenogermImplanted".Translate(occupant.Named("PAWN"), label), occupant,
				MessageTypeDefOf.PositiveEvent);
		}
	}

	/// <summary>
	/// Right-click a xenogerm with a colonist selected: "Implant in a biosculpter pod". Picks the nearest pod that can
	/// take the pawn now; vanilla's own surgery option stays next to it.
	/// </summary>
	public class FloatMenuOptionProvider_XenogermInPod : FloatMenuOptionProvider
	{
		protected override bool Drafted => true;
		protected override bool Undrafted => true;
		protected override bool Multiselect => false;
		protected override bool RequiresManipulation => true;

		protected override bool AppliesInt(FloatMenuContext context) =>
			ModsConfig.BiotechActive && context.FirstSelectedPawn.IsColonistPlayerControlled && context.FirstSelectedPawn.genes != null;

		protected override FloatMenuOption? GetSingleOptionFor(Thing clickedThing, FloatMenuContext context)
		{
			if (!(clickedThing is Xenogerm germ))
			{
				return null;
			}
			Pawn pawn = context.FirstSelectedPawn;
			string label = "GM_ImplantXenogermInPod".Translate(germ.LabelShort);
			if (!pawn.CanReserveAndReach(germ, PathEndMode.ClosestTouch, Danger.Deadly))
			{
				return new FloatMenuOption(label + ": " + "NoPath".Translate().CapitalizeFirst(), null);
			}
			string? firstReason = null;
			CompBiosculpterPod_ImplantXenogermCycle? best = null;
			float bestDist = float.MaxValue;
			foreach (Building pod in pawn.Map.listerBuildings.AllBuildingsColonistOfDef(GMDefOf.BiosculpterPod))
			{
				CompBiosculpterPod_ImplantXenogermCycle? cycle = pod.GetComp<CompBiosculpterPod_ImplantXenogermCycle>();
				if (cycle == null)
				{
					continue;
				}
				string? reason = cycle.OrderReason(pawn)
					?? (pawn.CanReach(pod, PathEndMode.InteractionCell, Danger.Deadly) ? null : (string)"NoPath".Translate());
				if (reason != null)
				{
					firstReason ??= reason;
					continue;
				}
				float dist = pod.Position.DistanceToSquared(germ.Position);
				if (dist < bestDist)
				{
					bestDist = dist;
					best = cycle;
				}
			}
			if (best == null)
			{
				return new FloatMenuOption(label + ": " + (firstReason ?? "GM_NoBiosculpterPod".Translate()), null);
			}
			CompBiosculpterPod_ImplantXenogermCycle chosen = best;
			return FloatMenuUtility.DecoratePrioritizedTask(
				new FloatMenuOption(label, () => chosen.ConfirmAndOrder(pawn, germ), germ, Color.white), pawn, germ);
		}
	}

	/// <summary>
	/// Removes one chosen gene, a xenogene or a germline gene (endogene). The tank pays as much cum as fabricating
	/// that gene. <see cref="germline"/> says which list the gene is taken from, since a pawn can have the same gene
	/// in both.
	/// </summary>
	public class CompBiosculpterPod_RemoveGeneCycle : CompBiosculpterPod_GeneCycle
	{
		public Pawn? target;
		public GeneDef? gene;
		public bool germline;

		private static List<Gene> GenesOf(Pawn pawn, bool germline) =>
			germline ? pawn.genes.Endogenes : pawn.genes.Xenogenes;

		private static bool HasAnyGene(Pawn pawn) =>
			pawn.genes != null && (pawn.genes.Xenogenes.Count > 0 || pawn.genes.Endogenes.Count > 0);

		public override int? CumCostFor(Pawn pawn) => gene != null ? GeneFabrication.RemovalCost(gene) : null;

		public override string? CannotUseReason() =>
			target == null || gene == null ? "GM_NoGeneChosen".Translate() : null;

		public override string? CannotUseReason(Pawn hauler, Pawn biosculptee)
		{
			string? reason = base.CannotUseReason(hauler, biosculptee);
			if (reason != null || target == null || gene == null)
			{
				return reason;
			}
			if (biosculptee != target)
			{
				return "GM_GeneRemovalOtherPawn".Translate(target.Named("PAWN"));
			}
			if (!GenesOf(biosculptee, germline).Any(g => g.def == gene))
			{
				return "GM_NoSuchGene".Translate(gene.label);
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
			if (reason == null && !HasAnyGene(selPawn))
			{
				reason = "GM_NoGenes".Translate();
			}
			if (reason != null)
			{
				yield return DisabledOption(reason);
				yield break;
			}
			yield return ChooserOption(() => ChooseGene(selPawn, selPawn));
		}

		// Always picks the gene anew: a gene chosen earlier belongs to whoever chose it.
		public override FloatMenuOption? ForcedOption(Pawn hauler, Pawn biosculptee)
		{
			string? reason = PawnReason(hauler, biosculptee);
			if (reason == null && !HasAnyGene(biosculptee))
			{
				reason = "GM_NoGenes".Translate();
			}
			return ForcedChooserOption(hauler, biosculptee, reason, () => ChooseGene(hauler, biosculptee));
		}

		/// <summary>The biosculptee's xenogenes, then their germline genes, priced and marked.</summary>
		private void ChooseGene(Pawn hauler, Pawn biosculptee)
		{
			var options = new List<FloatMenuOption>();
			foreach (bool fromGermline in new[] { false, true })
			{
				string kind = (fromGermline ? "GM_GeneKindGermline" : "GM_GeneKindXenogene").Translate();
				foreach (Gene g in GenesOf(biosculptee, fromGermline))
				{
					GeneDef def = g.def;
					int cost = GeneFabrication.RemovalCost(def);
					string label = def.LabelCap + " (" + kind + ") - " + "GM_FabricationCost".Translate(cost);
					string? reason = TankReason(cost);
					if (reason != null)
					{
						options.Add(new FloatMenuOption(label + ": " + reason, null, def.Icon, def.IconColor) { Disabled = true });
						continue;
					}
					options.Add(new FloatMenuOption(label, () => OrderRemoval(hauler, biosculptee, def, fromGermline), def.Icon, def.IconColor));
				}
			}
			Find.WindowStack.Add(new FloatMenu(options));
		}

		/// <summary>Sets the gene, then sends the biosculptee in (walking, or carried by the hauler).</summary>
		private void OrderRemoval(Pawn hauler, Pawn biosculptee, GeneDef def, bool fromGermline)
		{
			target = biosculptee;
			gene = def;
			germline = fromGermline;
			if (!TryOrderVanillaEnter(hauler, biosculptee))
			{
				target = null;
				gene = null;
				germline = false;
			}
		}

		public override void CycleCompleted(Pawn occupant)
		{
			GeneDef? def = gene;
			bool fromGermline = germline;
			target = null;
			gene = null;
			germline = false;
			if (def == null || occupant.genes == null)
			{
				return;
			}
			Gene? found = GenesOf(occupant, fromGermline).FirstOrDefault(g => g.def == def);
			if (found != null)
			{
				occupant.genes.RemoveGene(found);
				string kind = (fromGermline ? "GM_GeneKindGermline" : "GM_GeneKindXenogene").Translate();
				Messages.Message("GM_GeneRemoved".Translate(occupant.Named("PAWN"), def.label, kind),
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
			Scribe_Values.Look(ref germline, "gmRemoveGermline");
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
		private static void Postfix(Pawn hauler, Pawn biosculptee, CompBiosculpterPod_Cycle cycle, ref string __result)
		{
			if (__result == null && biosculptee != null && cycle is CompBiosculpterPod_GeneCycle gc)
			{
				__result = gc.CannotUseReason() ?? gc.CannotUseReason(hauler ?? biosculptee, biosculptee)!;
			}
		}
	}

	/// <summary>
	/// Hides the pod's "Begin ... cycle" buttons for our cycles: they are started by right-clicking (the pod, a xenogerm or
	/// a pawn), which the pod's description explains. Vanilla builds the buttons without a link to their cycle, so they
	/// are matched by label.
	/// </summary>
	[HarmonyPatch(typeof(CompBiosculpterPod), nameof(CompBiosculpterPod.CompGetGizmosExtra))]
	internal static class Patch_CompBiosculpterPod_HideGeneCycleGizmos
	{
		private static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> gizmos, CompBiosculpterPod __instance)
		{
			List<string> ours = __instance.parent.AllComps.OfType<CompBiosculpterPod_GeneCycle>()
				.Select(c => "BiosculpterPodCycleCommand".Translate(c.Props.label).ToString())
				.ToList();
			foreach (Gizmo gizmo in gizmos)
			{
				if (gizmo is Command_Action command && command.defaultLabel != null
					&& ours.Any(label => command.defaultLabel.StartsWith(label)))
				{
					continue;
				}
				yield return gizmo;
			}
		}
	}

	/// <summary>
	/// Adds our features to the descriptions of the buildings we extend: the biosculpter pod (gene cycles, cum tank,
	/// cum rush, how to start them) and the growth vat (cum tank, cum rush).
	/// </summary>
	[StaticConstructorOnStartup]
	internal static class BuildingDescriptions
	{
		static BuildingDescriptions()
		{
			Append("BiosculpterPod", "GM_BiosculpterPodDesc");
			Append("GrowthVat", "GM_GrowthVatDesc");
		}

		private static void Append(string defName, string key)
		{
			ThingDef? def = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
			if (def != null)
			{
				def.description = (def.description ?? "") + "\n\n" + key.Translate();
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

	// ===== The pawn fetches an item (genepack, xenogerm) and loads it into the pod; the vanilla enter job does the rest =====

	/// <summary>
	/// Fetch the item in A (from the ground, or from the gene bank in C), carry it to the pod in B, load it into the
	/// pod's item cycle that accepts it, and enter that cycle. Used by GM_ImplantGenepack and GM_ImplantXenogerm.
	/// When someone else is to go in (a prisoner, slave or downed pawn), they are the only entry of targetQueueA and
	/// the pawn carries them in afterwards with vanilla's carry job.
	/// </summary>
	public class JobDriver_ImplantGenepack : JobDriver
	{
		private const TargetIndex PackInd = TargetIndex.A;
		private const TargetIndex PodInd = TargetIndex.B;
		private const TargetIndex BankInd = TargetIndex.C;

		/// <summary>Marks the pawn who goes in, when it isn't the hauler.</summary>
		public static void SetBiosculptee(Job job, Pawn hauler, Pawn biosculptee)
		{
			if (biosculptee != hauler)
			{
				job.targetQueueA = new List<LocalTargetInfo> { biosculptee };
			}
		}

		/// <summary>Who goes in: the pawn itself, or the one it carries in (null once that one is gone).</summary>
		private Pawn? Biosculptee
		{
			get
			{
				if (job.targetQueueA.NullOrEmpty())
				{
					return pawn;
				}
				Pawn? other = job.targetQueueA[0].Pawn;
				return other == null || other.Destroyed || other.Dead ? null : other;
			}
		}

		private Thing Pod => job.GetTarget(PodInd).Thing;
		private CompBiosculpterPod? PodComp => (Pod as ThingWithComps)?.GetComp<CompBiosculpterPod>();

		/// <summary>The pod's item cycle that takes the fetched item.</summary>
		private CompBiosculpterPod_ItemCycle? Cycle
		{
			get
			{
				Thing? item = job.GetTarget(PackInd).Thing;
				return item == null ? null
					: (Pod as ThingWithComps)?.GetComps<CompBiosculpterPod_ItemCycle>().FirstOrDefault(c => c.Accepts(item));
			}
		}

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
				CompBiosculpterPod_ItemCycle? cycle = Cycle;
				Thing? carried = pawn.carryTracker.CarriedThing;
				if (cycle == null || carried == null || !cycle.Accepts(carried))
				{
					EndJobWith(JobCondition.Incompletable);
					return;
				}
				string label = carried.LabelShort;
				cycle.Load(carried);
				// If nobody can go in now, the item stays in the pod for the vanilla cycle option or eject.
				Pawn? biosculptee = Biosculptee;
				if (biosculptee == null || !cycle.TryOrderVanillaEnter(pawn, biosculptee))
				{
					Pawn who = biosculptee ?? job.targetQueueA[0].Pawn ?? pawn;
					Messages.Message("GM_CouldNotEnterPod".Translate(who.Named("PAWN"), label), Pod, MessageTypeDefOf.RejectInput, false);
				}
			};
			enter.defaultCompleteMode = ToilCompleteMode.Instant;
			yield return enter;
		}
	}
}
