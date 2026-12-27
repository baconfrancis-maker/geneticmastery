using System;
using System.Collections.Generic;
using System.Linq;
using Cumpilation.Common;
using HarmonyLib;
using rjw;
using Verse;

namespace GeneticMastery
{
	/// <summary>
	/// FIX 8, PATCH ON CUMPILATION (and on rjw-genes, in the RJWGenes integration): fluid bonuses belong to the pawn, not to
	/// the penis. Upstream multiplies blue balls, drained, lecithin and the fluid genes into the part's own number and
	/// divides them out later. A transplanted penis then lacks them, the old one keeps them, a reload loses track of the
	/// gene, blue balls lag up to 33 s behind an orgasm, and evergrowth's x100 limit counts them. Here nothing is written:
	/// the factor is worked out from what the pawn has right now, each time RJW calculates a part's fluid
	/// (Patch_HediffComp_SexPart_GetFluidMultiplier). Only real growth stays on the part.
	/// </summary>
	public static class PawnFluid
	{
		public const string Category = "GM.CumBalance.PawnFluid";

		/// <summary>Integrations add what else a pawn multiplies this part's fluid by (the fluid genes).</summary>
		public static readonly List<Func<Pawn, Hediff, float>> ExtraFactors = new List<Func<Pawn, Hediff, float>>();

		/// <summary>Set once Cumpilation's own writes are off; without that, its bonuses are on the part already.</summary>
		internal static bool cumpilationPatched;

		private static readonly Func<HediffComp_ChangeFluidfactorBasedOnSeverity, float> CalculateOutput =
			AccessTools.MethodDelegate<Func<HediffComp_ChangeFluidfactorBasedOnSeverity, float>>(
				AccessTools.Method(typeof(HediffComp_ChangeFluidfactorBasedOnSeverity), "CalculateOutput"));

		/// <summary>The factors at the start of the orgasm being worked out, for every part of that pawn.</summary>
		private static Dictionary<Hediff, float>? held;

		/// <summary>What the pawn's genes, drugs, blue balls and drained multiply this part's fluid by.</summary>
		public static float Factor(Pawn? pawn, Hediff part)
		{
			if (pawn?.health?.hediffSet == null)
			{
				return 1f;
			}
			if (held != null && held.TryGetValue(part, out float atStart))
			{
				return atStart;
			}
			float factor = 1f;
			if (cumpilationPatched)
			{
				foreach (Hediff hediff in pawn.health.hediffSet.hediffs)
				{
					if (hediff is not HediffWithComps { comps: { } comps })
					{
						continue;
					}
					foreach (HediffComp comp in comps)
					{
						// Blue balls and drained; then lecithin and the like.
						if (comp is HediffComp_ChangeFluidfactorBasedOnSeverity oscillation && Targets(oscillation.Props, pawn, part))
						{
							factor *= CalculateOutput(oscillation);
						}
						else if (comp is HediffComp_FluidAmountChange drug && Targets(drug.Props, pawn, part))
						{
							factor *= drug.Props.multiplier;
						}
					}
				}
			}
			foreach (Func<Pawn, Hediff, float> extra in ExtraFactors)
			{
				factor *= extra(pawn, part);
			}
			return Math.Max(0f, factor);
		}

		private static bool Targets(HediffCompProperties_PartTargetting props, Pawn pawn, Hediff part) =>
			props.GetSexPartHediffs(pawn).Any(p => ReferenceEquals(p, part));

		/// <summary>
		/// An orgasm empties blue balls in the middle of RJW's SatisfyPersonal, before some other mods (the living cumbucket)
		/// have taken their cum. They all get the amount the orgasm started with.
		/// </summary>
		internal static void Hold(Pawn? pawn)
		{
			held = null;
			if (pawn?.health?.hediffSet != null)
			{
				held = Genital_Helper.get_AllPartsHediffList(pawn).Distinct().ToDictionary(p => p, p => Factor(pawn, p));
			}
		}

		internal static void Release() => held = null;
	}

	[HarmonyPatchCategory(PawnFluid.Category)]
	[HarmonyPatch(typeof(HediffComp_ChangeFluidfactorBasedOnSeverity))]
	internal static class Patch_ChangeFluidfactor_NoWrites
	{
		[HarmonyPrefix, HarmonyPatch(nameof(HediffComp_ChangeFluidfactorBasedOnSeverity.CompPostTick))]
		private static bool CompPostTick() => false;

		[HarmonyPrefix, HarmonyPatch(nameof(HediffComp_ChangeFluidfactorBasedOnSeverity.CompPostPostRemoved))]
		private static bool CompPostPostRemoved() => false;
	}

	[HarmonyPatchCategory(PawnFluid.Category)]
	[HarmonyPatch(typeof(HediffComp_FluidAmountChange))]
	internal static class Patch_FluidAmountChange_NoWrites
	{
		[HarmonyPrefix, HarmonyPatch(nameof(HediffComp_FluidAmountChange.CompPostPostAdd))]
		private static bool CompPostPostAdd() => false;

		[HarmonyPrefix, HarmonyPatch(nameof(HediffComp_FluidAmountChange.CompPostPostRemoved))]
		private static bool CompPostPostRemoved() => false;
	}

	[HarmonyPatchCategory(PawnFluid.Category)]
	[HarmonyPatch(typeof(SexUtility), nameof(SexUtility.SatisfyPersonal))]
	internal static class Patch_SatisfyPersonal_HoldFluid
	{
		[HarmonyPriority(Priority.First)]
		private static void Prefix(SexProps props) => PawnFluid.Hold(props?.pawn);

		private static void Finalizer() => PawnFluid.Release();
	}
}
