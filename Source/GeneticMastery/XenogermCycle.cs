using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace GeneticMastery
{
	/// <summary>
	/// Implants a whole xenogerm the way vanilla surgery does (<see cref="GeneUtility.ImplantXenogermItem"/>: custom
	/// xenotype name and icon, all xenogenes replaced, genes regrowing), but with nobody else needed, so a lone colonist can
	/// do it. No xenogermination coma: they spend the time in the machine instead (six gene cycles, 2 days by default,
	/// vanilla's average coma). Costs more DNA per point than a gene implant, because it does everything at once.
	/// </summary>
	public class CompBiosculpterPod_ImplantXenogermCycle : CompBiosculpterPod_ItemCycle
	{
		public Xenogerm? Loaded => LoadedThing as Xenogerm;

		public override bool Accepts(Thing thing) => thing is Xenogerm;
		protected override string HolderSaveKey => "gmXenogerm";
		protected override string EjectLabelKey => "GM_EjectXenogerm";

		/// <summary>
		/// Implant price x the xenogerm factor, for the pawn's germline and the xenogerm's genes (the old xenogenes go), at
		/// least one point.
		/// </summary>
		public static int ImplantCost(Pawn pawn, Xenogerm germ)
		{
			GMSettings s = GeneticMasteryMod.Settings;
			int complexity = pawn.genes.Endogenes.Sum(g => g.def.biostatCpx) + germ.GeneSet.GenesListForReading.Sum(g => g.biostatCpx);
			return Mathf.RoundToInt(Mathf.Max(1, complexity) * s.implantCumPerPoint * s.xenogermCostFactor);
		}

		public override int DnaCostFor(Pawn pawn) =>
			Loaded is { GeneSet: not null } germ && pawn.genes != null ? ImplantCost(pawn, germ) : 0;

		private static string? XenogermReason(Pawn pawn, Xenogerm germ)
		{
			if (germ.GeneSet == null)
			{
				return "GM_NoXenogermLoaded".Translate();
			}
			int after = GeneUtility.MetabolismAfterImplanting(pawn, germ.GeneSet);
			if (after < GeneTuning.BiostatRange.min)
			{
				return "GM_MetabolismTooLow".Translate(after, GeneTuning.BiostatRange.min);
			}
			return germ.PawnIdeoDisallowsImplanting(pawn) ? "IdeoligionForbids".Translate() : null;
		}

		public override string? CannotUseReason(Pawn hauler, Pawn biosculptee) =>
			base.CannotUseReason(hauler, biosculptee)
			?? (Loaded is { } germ ? XenogermReason(biosculptee, germ) : "GM_NoXenogermLoaded".Translate());

		// ===== Choosing a xenogerm =====

		public override FloatMenuOption? MenuOption(Pawn pawn) =>
			ChooserOption(Props.label, PawnReason(pawn, pawn), () => ChooseXenogerm(pawn));

		private IEnumerable<Xenogerm> AvailableXenogerms(Pawn pawn) =>
			Loaded is { } loaded
				? new[] { loaded }
				: parent.Map.listerThings.ThingsOfDef(ThingDefOf.Xenogerm).OfType<Xenogerm>()
					.Where(g => !g.IsForbidden(pawn) && pawn.CanReserveAndReach(g, PathEndMode.ClosestTouch, Danger.Deadly));

		private void ChooseXenogerm(Pawn pawn)
		{
			var options = new List<FloatMenuOption>();
			foreach (Xenogerm germ in AvailableXenogerms(pawn))
			{
				Xenogerm g = germ;
				string label = germ.LabelCap + (germ == Loaded ? " (" + "GM_InSculpter".Translate() + ")" : "");
				string? reason = XenogermReason(pawn, germ);
				if (reason == null)
				{
					int cost = ImplantCost(pawn, germ);
					label += " - " + "GM_DnaCost".Translate(cost);
					reason = Pod.Tank.TooLowReason(cost);
				}
				options.Add(reason != null
					? new FloatMenuOption(label + ": " + reason, null, germ, Color.white)
					: new FloatMenuOption(label, () => ConfirmAndOrder(pawn, g), germ, Color.white));
			}
			if (options.Count == 0)
			{
				options.Add(new FloatMenuOption("GM_NoXenogermsAvailable".Translate(), null));
			}
			Find.WindowStack.Add(new FloatMenu(options));
		}

		/// <summary>Vanilla's implant warnings (xenogenes overwritten, new metabolism), then the order.</summary>
		private void ConfirmAndOrder(Pawn pawn, Xenogerm germ)
		{
			int ticks = Mathf.RoundToInt(Props.durationDays * GenDate.TicksPerDay / Pod.GetCycleSpeedFactorForPawn(pawn));
			TaggedString text = "GM_ImplantXenogermConfirm".Translate(pawn.Named("PAWN"), germ.LabelCap.Named("XENOGERM"),
				ticks.ToStringTicksToPeriod().Named("DURATION"), ImplantCost(pawn, germ).Named("COST"));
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
			if (germ == Loaded)
			{
				TryOrderEnter(pawn);
				return;
			}
			CancelSurgeryBills(germ);
			OrderFetch(pawn, germ, null);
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
				if (p.BillStack?.Bills.FirstOrDefault(b => b.xenogerm == germ) is { } bill)
				{
					p.BillStack.Delete(bill);
				}
			}
		}

		public override void CycleCompleted(Pawn occupant)
		{
			if (Loaded is not { } germ || occupant.genes == null)
			{
				return;
			}
			GeneUtility.ImplantXenogermItem(occupant, germ);
			string label = germ.LabelCap;
			holder.ClearAndDestroyContents();
			Messages.Message("GM_XenogermImplanted".Translate(occupant.Named("PAWN"), label), occupant, MessageTypeDefOf.PositiveEvent);
		}
	}
}
