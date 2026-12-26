using HarmonyLib;
using rjw;
using Verse;

namespace GeneticMastery
{
	/// <summary>
	/// The most cum one penis makes per orgasm (setting, default 1000), however many genes, cycles and drugs are combined.
	/// Applied where RJW works out a penis's fluid, so buckets, onaholes, spill, filth and swallowing all see the capped
	/// amount. The part's own multiplier is never changed: raising or removing the cap gives the full amount back.
	/// </summary>
	public static class OutputCap
	{
		/// <summary>Cumpilation's rate: one cum item per 25 fluid.</summary>
		public const float FluidPerCum = 25f;

		/// <summary>Set while CumSpill has scaled a part down to a swallowed amount that is within the cap already.</summary>
		internal static bool suspended;

		/// <summary>What a penis's fluid is multiplied by to stay within the cap. 0 = no cap.</summary>
		public static float Scale(float fluid, int maxCum) =>
			maxCum > 0 && fluid > maxCum * FluidPerCum ? maxCum * FluidPerCum / fluid : 1f;

		/// <summary>The part's fluid multiplier as RJW calculates it, without the cap.</summary>
		private static float RawMultiplier(HediffComp_SexPart comp) =>
			comp.Def.GetFluidMultiplier(comp.GetSeverity(), comp.partFluidMultiplier, comp.GetBodySize(), SexUtility.ScaleToHumanAge(comp.Pawn));

		internal static float RawFluid(HediffComp_SexPart comp) => comp.Def.GetFluidAmount(RawMultiplier(comp));

		internal static float ScaleFor(HediffComp_SexPart comp)
		{
			int max = GeneticMasteryMod.Settings.maxCumPerOrgasm;
			return suspended || max <= 0 || comp.Pawn == null || !Genital_Helper.is_penis(comp.parent) ? 1f : Scale(RawFluid(comp), max);
		}
	}

	[HarmonyPatch(typeof(HediffComp_SexPart), nameof(HediffComp_SexPart.GetFluidMultiplier))]
	internal static class Patch_HediffComp_SexPart_GetFluidMultiplier
	{
		private static void Postfix(HediffComp_SexPart __instance, ref float __result)
		{
			__result *= OutputCap.ScaleFor(__instance);
		}
	}
}
