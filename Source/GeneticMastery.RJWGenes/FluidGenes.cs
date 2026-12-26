using HarmonyLib;
using RJW_Genes;
using Verse;

namespace GeneticMastery.RJWGenes
{
	/// <summary>
	/// For the fluid reset fix (FluidReset.cs): rjw-genes applies its fluid genes to the parts once, when the gene is added.
	/// Put the active ones back after a reset, and mark them as applied, so removing the gene divides by it again.
	/// </summary>
	internal static class FluidGenes
	{
		private static readonly AccessTools.FieldRef<Gene_ChangeFluidAmount, bool> Applied =
			AccessTools.FieldRefAccess<Gene_ChangeFluidAmount, bool>("has_been_fired");

		/// <summary>What the active fluid genes multiply a penis by, for the huge balls gene.</summary>
		internal static float Factor(Pawn pawn)
		{
			float factor = 1f;
			foreach (Gene gene in pawn.genes.GenesListForReading)
			{
				if (gene is Gene_ChangeFluidAmount && gene.Active)
				{
					factor *= FluidUtility.LookupFluidMultiplier(gene);
				}
			}
			return factor;
		}

		internal static void Reapply(Pawn pawn)
		{
			if (pawn.genes == null)
			{
				return;
			}
			foreach (Gene gene in pawn.genes.GenesListForReading)
			{
				if (gene is Gene_ChangeFluidAmount amount)
				{
					if (gene.Active)
					{
						FluidUtility.MultiplyFluidAmountBy(pawn, FluidUtility.LookupFluidMultiplier(gene));
					}
					Applied(amount) = gene.Active;
				}
				else if (gene is Gene_ChangeFluidType type)
				{
					type.Apply();
				}
			}
		}
	}
}
