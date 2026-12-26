using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Cumpilation.Common;
using Cumpilation.Fluids;
using HarmonyLib;
using rjw;
using Verse;

namespace GeneticMastery
{
	/// <summary>
	/// FIX 10, PATCH ON CUMPILATION (Comp_BiosculpterPod_ResetFluidAmountCycle.CycleCompleted): the fluid reset cycle sets
	/// each part's own multiplier to its def's fluidMultiplier. RJW multiplies by that def value again (so demon tentacles
	/// end up at x4 instead of x2), and everything that is multiplied into the part and divided out later is lost: genes the
	/// pawn still has, blue balls, drained, lecithin. When those end, the part drops far below normal. This sets the part to
	/// x1 and multiplies back in what is still active, so the cycle also repairs a pawn after a penis transplant.
	/// Genes that grow the part a little each day need nothing: they go on from x1.
	/// </summary>
	public static class FluidReset
	{
		public const string Category = "GM.CumBalance.FluidReset";

		/// <summary>Integrations add the genes that change a part once, when the gene is added.</summary>
		public static readonly List<Action<Pawn>> ReapplyGenes = new List<Action<Pawn>>();

		private static readonly FieldInfo LastMultiplier =
			AccessTools.Field(typeof(HediffComp_ChangeFluidfactorBasedOnSeverity), "lastMultiplier");
		private static readonly FieldInfo StoredHediffs = AccessTools.Field(typeof(HediffComp_FluidAmountChange), "storedHediffs");

		internal static void Finish(Pawn pawn)
		{
			foreach (Hediff hediff in Genital_Helper.get_AllPartsHediffList(pawn))
			{
				if (hediff is ISexPartHediff part && part.GetPartComp() is { Fluid: not null } comp)
				{
					comp.partFluidMultiplier = 1f;
				}
			}
			foreach (Action<Pawn> reapply in ReapplyGenes)
			{
				reapply(pawn);
			}
			foreach (Hediff hediff in pawn.health.hediffSet.hediffs)
			{
				// Blue balls and drained: divided out of every part they target.
				if (hediff.TryGetComp<HediffComp_ChangeFluidfactorBasedOnSeverity>() is { } oscillation
					&& LastMultiplier.GetValue(oscillation) is float last && last > 0f)
				{
					foreach (ISexPartHediff part in oscillation.Props.GetSexPartHediffs(pawn))
					{
						part.GetPartComp().partFluidMultiplier *= last;
					}
				}
				// Lecithin and the like: divided out of the parts they were applied to.
				if (hediff.TryGetComp<HediffComp_FluidAmountChange>() is { } drug
					&& StoredHediffs.GetValue(drug) is List<Hediff> stored)
				{
					foreach (ISexPartHediff part in stored.Where(h => h != null && h.pawn == pawn).OfType<ISexPartHediff>())
					{
						part.GetPartComp().partFluidMultiplier *= drug.Props.multiplier;
					}
				}
			}
		}
	}

	[HarmonyPatchCategory(FluidReset.Category)]
	[HarmonyPatch(typeof(Comp_BiosculpterPod_ResetFluidAmountCycle), nameof(Comp_BiosculpterPod_ResetFluidAmountCycle.CycleCompleted))]
	internal static class Patch_ResetFluidAmountCycle_CycleCompleted
	{
		private static void Postfix(Pawn occupant)
		{
			// Upstream does nothing for minors.
			if (CumBalance.Settings.cbFluidReset && occupant.ageTracker.Adult)
			{
				FluidReset.Finish(occupant);
			}
		}
	}
}
