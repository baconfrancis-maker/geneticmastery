using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace GeneticMastery
{
	/// <summary>
	/// Right-click a prisoner, a slave, a downed colonist or a downed wild pawn with a pawn selected: one "Biosculpt..."
	/// entry, which opens a second menu with one entry per cycle of the pod tuned to them, else of the nearest free pod.
	/// The selected pawn carries them in with vanilla's carry job. Our gene cycles open their picker first ("Gene
	/// implant (genepack)..."): the selected pawn fetches the item, loads it, then carries the pawn in.
	/// Replaces vanilla's FloatMenuOptionProvider_CarryToBiosculpterPod (switched off below), which took only
	/// prisoners and downed colonists, gave long labels and stopped listing at the first cycle it could not start.
	/// Colonists who aren't downed walk in themselves, from the pod's own menu.
	/// </summary>
	public class FloatMenuOptionProvider_Biosculpt : FloatMenuOptionProvider
	{
		protected override bool Drafted => true;
		protected override bool Undrafted => true;
		protected override bool Multiselect => false;
		protected override bool RequiresManipulation => true;

		protected override bool AppliesInt(FloatMenuContext context) => ModsConfig.IdeologyActive;

		/// <summary>Whether someone else may put this pawn in a pod.</summary>
		public static bool CanBePutIn(Pawn p)
		{
			if (p.IsPrisonerOfColony)
			{
				return !PrisonBreakUtility.IsPrisonBreaking(p);
			}
			return p.IsSlaveOfColony || (p.Downed && (p.IsColonist || p.IsWildMan()));
		}

		/// <summary>Pawns who don't go in by choice: they get the forced-biosculpting memory.</summary>
		public static bool Unwilling(Pawn p) => p.IsPrisonerOfColony || p.IsSlaveOfColony || p.IsWildMan();

		public override IEnumerable<FloatMenuOption> GetOptionsFor(Pawn clickedPawn, FloatMenuContext context)
		{
			Pawn hauler = context.FirstSelectedPawn;
			if (!CanBePutIn(clickedPawn)
				|| !hauler.CanReserveAndReach(clickedPawn, PathEndMode.OnCell, Danger.Deadly, 1, -1, null, true))
			{
				yield break;
			}
			Thing? pod = CompBiosculpterPod.FindPodFor(hauler, clickedPawn, true)
				?? CompBiosculpterPod.FindPodFor(hauler, clickedPawn, false);
			if (pod == null || !pod.TryGetComp(out CompBiosculpterPod podComp))
			{
				yield break;
			}
			if (clickedPawn.IsQuestLodger() || clickedPawn.GetExtraHostFaction() != null)
			{
				string reason = clickedPawn.IsQuestLodger()
					? "CryptosleepCasketGuestsNotAllowed".Translate()
					: "CryptosleepCasketGuestPrisonersNotAllowed".Translate();
				yield return new FloatMenuOption("GM_BiosculptBlocked".Translate(reason), null, revalidateClickTarget: clickedPawn);
				yield break;
			}
			// One entry that opens the cycles as a second menu, so the pawn's right-click menu stays short. The cycles are
			// worked out when it is clicked, so their reasons are current.
			yield return new FloatMenuOption("GM_BiosculptMenu".Translate(), () =>
			{
				var options = new List<FloatMenuOption>();
				foreach (CompBiosculpterPod_Cycle cycle in podComp.AvailableCycles)
				{
					FloatMenuOption? option = (cycle as CompBiosculpterPod_GeneCycle)?.ForcedOption(hauler, clickedPawn);
					options.Add(option ?? CarryInOption(podComp, cycle, hauler, clickedPawn));
				}
				Find.WindowStack.Add(new FloatMenu(options));
			}, revalidateClickTarget: clickedPawn);
		}

		/// <summary>"Biosculpt: cycle": the hauler carries the pawn in, or the entry is greyed out with the reason.</summary>
		private static FloatMenuOption CarryInOption(CompBiosculpterPod pod, CompBiosculpterPod_Cycle cycle, Pawn hauler, Pawn takee)
		{
			string? reason = pod.CannotUseNowCycleReason(cycle) ?? pod.CannotUseNowPawnCycleReason(hauler, takee, cycle);
			if (reason != null)
			{
				return DisabledOption(cycle.Props.label, reason, takee);
			}
			return Option("GM_BiosculptOption".Translate(cycle.Props.label.CapitalizeFirst()), () =>
			{
				if (!pod.CanAcceptOnceCycleChosen(takee))
				{
					Messages.Message("CannotCarryToBiosculpterPod".Translate() + ": " + "NoBiosculpterPod".Translate(),
						takee, MessageTypeDefOf.RejectInput, false);
					return;
				}
				pod.PrepareCycleJob(hauler, takee, cycle, pod.MakeCarryToBiosculpterJob(takee));
			}, hauler, takee);
		}

		public static FloatMenuOption Option(string label, Action action, Pawn hauler, Pawn takee) =>
			FloatMenuUtility.DecoratePrioritizedTask(
				new FloatMenuOption(label, action, revalidateClickTarget: takee), hauler, takee);

		public static FloatMenuOption DisabledOption(string cycleLabel, string reason, Pawn takee) =>
			new FloatMenuOption("GM_BiosculptOptionDisabled".Translate(cycleLabel.CapitalizeFirst(), reason), null, revalidateClickTarget: takee);
	}

	/// <summary>Vanilla's carry-to-pod entries are replaced by ours (<see cref="FloatMenuOptionProvider_Biosculpt"/>).</summary>
	[HarmonyPatch(typeof(FloatMenuOptionProvider_CarryToBiosculpterPod), "AppliesInt")]
	internal static class Patch_FloatMenuOptionProvider_CarryToBiosculpterPod_AppliesInt
	{
		private static bool Prefix(ref bool __result)
		{
			__result = false;
			return false;
		}
	}

	/// <summary>Prisoners, slaves and wild pawns put in a pod (by anyone) remember it badly.</summary>
	[HarmonyPatch(typeof(CompBiosculpterPod), nameof(CompBiosculpterPod.TryAcceptPawn),
		new[] { typeof(Pawn), typeof(CompBiosculpterPod_Cycle) })]
	internal static class Patch_CompBiosculpterPod_TryAcceptPawn_ForcedMemory
	{
		private static void Postfix(Pawn pawn, bool __result)
		{
			if (__result && pawn != null && FloatMenuOptionProvider_Biosculpt.Unwilling(pawn))
			{
				pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(GMDefOf.GM_ForcedIntoBiosculpter);
			}
		}
	}

	/// <summary>
	/// The pod's own menu: vanilla also lists our gene cycles, as "Cannot start gene implant cycle: ..." while no
	/// genepack, xenogerm or gene is chosen yet. Our own entries ("Gene implant (genepack)...") cover those cycles, so
	/// the duplicates go.
	/// </summary>
	[HarmonyPatch(typeof(CompBiosculpterPod), nameof(CompBiosculpterPod.CompFloatMenuOptions))]
	internal static class Patch_CompBiosculpterPod_CompFloatMenuOptions
	{
		private static IEnumerable<FloatMenuOption> Postfix(IEnumerable<FloatMenuOption> values, CompBiosculpterPod __instance)
		{
			List<string>? hidden = null;
			foreach (CompBiosculpterPod_Cycle cycle in __instance.AvailableCycles)
			{
				if (cycle is CompBiosculpterPod_GeneCycle gc && gc.CannotUseReason() != null)
				{
					(hidden ??= new List<string>()).Add(CompBiosculpterPod.CannotStartText(cycle, ""));
				}
			}
			foreach (FloatMenuOption option in values)
			{
				if (hidden == null || option.action != null || !hidden.Any(prefix => option.Label.StartsWith(prefix)))
				{
					yield return option;
				}
			}
		}
	}
}
