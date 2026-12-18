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

		/// <summary>The pod's cum tank (see <see cref="CumTank"/>).</summary>
		public CompRefuelable? Tank => CumTank.Of(parent);

		/// <summary>Cum this pawn's cycle takes from the tank, or null while nothing is chosen.</summary>
		public abstract int? CumCostFor(Pawn pawn);

		/// <summary>Why the tank can't pay this cost, or null.</summary>
		protected string? TankReason(int cost) => CumTank.TooLowReason(parent, cost);

		/// <summary>Takes the cost from the tank. Called when the pawn enters the pod.</summary>
		public void PayFromTank(int cost) => CumTank.Pay(parent, cost);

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

		public override string? CannotUseReason(Pawn biosculptee) => PawnReason(biosculptee);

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
			yield return new FloatMenuOption("GM_ImplantXenogermOption".Translate(Props.LabelCap), () => ChooseXenogerm(selPawn));
		}

		private void ChooseXenogerm(Pawn pawn)
		{
			var options = new List<FloatMenuOption>();
			foreach (Thing thing in parent.Map.listerThings.ThingsOfDef(ThingDefOf.Xenogerm))
			{
				if (thing is Xenogerm germ && !germ.IsForbidden(pawn)
					&& pawn.CanReserveAndReach(germ, PathEndMode.ClosestTouch, Danger.Deadly))
				{
					options.Add(new FloatMenuOption(germ.LabelCap, () => ConfirmAndOrder(pawn, germ), germ, Color.white));
				}
			}
			if (options.Count == 0)
			{
				options.Add(new FloatMenuOption("GM_NoXenogermsAvailable".Translate(), null) { Disabled = true });
			}
			Find.WindowStack.Add(new FloatMenu(options));
		}

		/// <summary>Vanilla's implant warning (xenogenes overwritten, new metabolism), then the order.</summary>
		public void ConfirmAndOrder(Pawn pawn, Xenogerm germ)
		{
			TaggedString text = "GM_ImplantXenogermConfirm".Translate(pawn.Named("PAWN"), germ.LabelCap.Named("XENOGERM"),
				CycleTicksFor(pawn).ToStringTicksToPeriod().Named("DURATION"));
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
			Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(text, () => OrderImplant(pawn, germ), true));
		}

		private void OrderImplant(Pawn pawn, Xenogerm germ)
		{
			CancelSurgeryBills(germ);
			Job job = JobMaker.MakeJob(GMDefOf.GM_ImplantXenogerm, germ, parent);
			job.count = 1;
			pawn.jobs.TryTakeOrderedJob(job, JobTag.Misc, false);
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

	// ===== The pawn fetches an item (genepack, xenogerm) and loads it into the pod; the vanilla enter job does the rest =====

	/// <summary>
	/// Fetch the item in A (from the ground, or from the gene bank in C), carry it to the pod in B, load it into the
	/// pod's item cycle that accepts it, and enter that cycle. Used by GM_ImplantGenepack and GM_ImplantXenogerm.
	/// </summary>
	public class JobDriver_ImplantGenepack : JobDriver
	{
		private const TargetIndex PackInd = TargetIndex.A;
		private const TargetIndex PodInd = TargetIndex.B;
		private const TargetIndex BankInd = TargetIndex.C;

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
				// If the pawn can't go in now, the item stays in the pod for the vanilla cycle option or eject.
				if (!cycle.TryOrderVanillaEnter(pawn, true))
				{
					Messages.Message("GM_CouldNotEnterPod".Translate(pawn.Named("PAWN"), label), Pod, MessageTypeDefOf.RejectInput, false);
				}
			};
			enter.defaultCompleteMode = ToilCompleteMode.Instant;
			yield return enter;
		}
	}
}
