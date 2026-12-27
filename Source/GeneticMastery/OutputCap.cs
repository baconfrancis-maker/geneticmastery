using HarmonyLib;
using rjw;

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
	}

	/// <summary>Every fluid amount goes through here: the part's own multiplier, times the pawn's bonuses, up to the cap.</summary>
	[HarmonyPatch(typeof(HediffComp_SexPart), nameof(HediffComp_SexPart.GetFluidMultiplier))]
	internal static class Patch_HediffComp_SexPart_GetFluidMultiplier
	{
		private static void Postfix(HediffComp_SexPart __instance, ref float __result)
		{
			if (__instance.Pawn == null)
			{
				return;
			}
			__result *= PawnFluid.Factor(__instance.Pawn, __instance.parent);
			if (!OutputCap.suspended && Genital_Helper.is_penis(__instance.parent))
			{
				__result *= OutputCap.Scale(__instance.Def.GetFluidAmount(__result), GeneticMasteryMod.Settings.maxCumPerOrgasm);
			}
		}
	}
}
