using HarmonyLib;
using rjw;
using RJW_Genes;
using Verse;

namespace GeneticMastery.RJWGenes
{
	/// <summary>
	/// FIX 8 for rjw-genes' fluid genes (no, much and very much fluid; see PawnFluid): the bonus counts for whatever penis or
	/// vagina the pawn has, while the gene is active. Upstream multiplies the parts once when the gene is added and divides
	/// once when it is removed, tracked by has_been_fired, which isn't even saved.
	/// </summary>
	internal static class PawnFluidGenes
	{
		internal static readonly AccessTools.FieldRef<Gene_ChangeFluidAmount, bool> Applied =
			AccessTools.FieldRefAccess<Gene_ChangeFluidAmount, bool>("has_been_fired");

		/// <summary>The same parts as upstream's FluidUtility.MultiplyFluidAmountBy.</summary>
		internal static float Factor(Pawn pawn, Hediff part)
		{
			float factor = 1f;
			if (pawn.genes != null && (Genital_Helper.is_penis(part) || Genital_Helper.is_vagina(part)))
			{
				foreach (Gene gene in pawn.genes.GenesListForReading)
				{
					if (gene is Gene_ChangeFluidAmount && gene.Active)
					{
						factor *= FluidUtility.LookupFluidMultiplier(gene);
					}
				}
			}
			return factor;
		}
	}

	/// <summary>Upstream only multiplies when the flag is off, and only divides when it is on.</summary>
	[HarmonyPatchCategory(HarmonyInit.CategoryPawnFluid)]
	[HarmonyPatch(typeof(Gene_ChangeFluidAmount))]
	internal static class Patch_ChangeFluidAmount_NoWrites
	{
		[HarmonyPrefix, HarmonyPatch(nameof(Gene_ChangeFluidAmount.PostAdd))]
		private static void PostAdd(Gene_ChangeFluidAmount __instance) => PawnFluidGenes.Applied(__instance) = true;

		[HarmonyPrefix, HarmonyPatch(nameof(Gene_ChangeFluidAmount.PostRemove))]
		private static void PostRemove(Gene_ChangeFluidAmount __instance) => PawnFluidGenes.Applied(__instance) = false;
	}
}
