using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
using rjw;
using RJW_Genes;
using Verse;

namespace GeneticMastery.RJWGenes
{
	/// <summary>
	/// FIX 11, PATCH ON RJW GENES (Gene_ChangeFluidAmount: little, much and very much fluid): the gene multiplies the parts
	/// once when added and divides once when removed, but the field that remembers this (has_been_fired) isn't saved. After
	/// a reload, removing the gene leaves its bonus behind, and adding it again (another genepack, a new xenogerm)
	/// multiplies a second time: x15 becomes x225. It also divides parts that never got the bonus, such as a transplanted
	/// penis. This remembers, and saves, which parts got it, and takes it back from exactly those.
	/// Remove when rjw-genes saves this itself.
	/// </summary>
	internal static class FluidGeneMemory
	{
		private sealed class Memory
		{
			/// <summary>The parts this gene multiplied. Null = not applied.</summary>
			public List<Hediff>? parts;
		}

		private static readonly ConditionalWeakTable<Gene, Memory> Memories = new ConditionalWeakTable<Gene, Memory>();

		internal static readonly AccessTools.FieldRef<Gene_ChangeFluidAmount, bool> Applied =
			AccessTools.FieldRefAccess<Gene_ChangeFluidAmount, bool>("has_been_fired");

		/// <summary>The parts FluidUtility.MultiplyFluidAmountBy changes.</summary>
		private static List<Hediff> PartsOf(Pawn pawn) =>
			Genital_Helper.get_PartsHediffList(pawn, Genital_Helper.get_genitalsBPR(pawn))
				.Where(h => h is ISexPartHediff && (Genital_Helper.is_penis(h) || Genital_Helper.is_vagina(h))).ToList();

		/// <summary>The gene has just been applied to all current parts, or (false) counts as not applied.</summary>
		internal static void Remember(Gene_ChangeFluidAmount gene, bool applied)
		{
			Applied(gene) = applied;
			Memories.GetOrCreateValue(gene).parts = applied ? PartsOf(gene.pawn) : null;
		}

		/// <summary>Divides the parts that got the bonus and are still on the pawn.</summary>
		internal static void TakeBack(Gene_ChangeFluidAmount gene)
		{
			if (Applied(gene))
			{
				List<Hediff> current = PartsOf(gene.pawn);
				List<Hediff> got = Memories.GetOrCreateValue(gene).parts ?? current;
				float multiplier = FluidUtility.LookupFluidMultiplier(gene);
				foreach (Hediff part in current.Where(got.Contains))
				{
					if (multiplier > 0f)
					{
						((ISexPartHediff)part).GetPartComp().partFluidMultiplier /= multiplier;
					}
				}
			}
			Remember(gene, false);
		}

		internal static void Expose(Gene_ChangeFluidAmount gene)
		{
			Memory memory = Memories.GetOrCreateValue(gene);
			bool applied = Applied(gene);
			bool known = true;
			if (Scribe.mode == LoadSaveMode.Saving)
			{
				// Only parts still there: a reference to a removed one couldn't be loaded.
				memory.parts = applied && gene.pawn != null
					? PartsOf(gene.pawn).Where(p => memory.parts == null || memory.parts.Contains(p)).ToList()
					: null;
			}
			Scribe_Values.Look(ref known, "gmFluidKnown", false, true);
			Scribe_Values.Look(ref applied, "gmFluidApplied", false, true);
			Scribe_Collections.Look(ref memory.parts, "gmFluidParts", LookMode.Reference);
			if (Scribe.mode == LoadSaveMode.LoadingVars)
			{
				Applied(gene) = applied;
				if (!known)
				{
					Unknown.Add(gene, Marker);
				}
			}
			else if (Scribe.mode == LoadSaveMode.PostLoadInit)
			{
				if (Unknown.TryGetValue(gene, out _))
				{
					// Saved before this fix: a pawn with genitals had it applied. Which parts got it can't be known.
					Unknown.Remove(gene);
					Remember(gene, gene.pawn?.health?.hediffSet != null && !GenitaliaUtility.PawnStillNeedsGenitalia(gene.pawn));
				}
				else if (Applied(gene))
				{
					memory.parts ??= new List<Hediff>();
					memory.parts.RemoveAll(p => p == null);
				}
			}
		}

		private static readonly object Marker = new object();
		private static readonly ConditionalWeakTable<Gene, object> Unknown = new ConditionalWeakTable<Gene, object>();
	}

	[HarmonyPatchCategory(HarmonyInit.CategoryFluidGenes)]
	[HarmonyPatch(typeof(Gene_ChangeFluidAmount), nameof(Gene_ChangeFluidAmount.PostAdd))]
	internal static class Patch_ChangeFluidAmount_PostAdd
	{
		private static void Prefix(Gene_ChangeFluidAmount __instance, out bool __state) =>
			__state = FluidGeneMemory.Applied(__instance);

		private static void Postfix(Gene_ChangeFluidAmount __instance, bool __state)
		{
			if (!__state && FluidGeneMemory.Applied(__instance))
			{
				FluidGeneMemory.Remember(__instance, true);
			}
		}
	}

	[HarmonyPatchCategory(HarmonyInit.CategoryFluidGenes)]
	[HarmonyPatch(typeof(Gene_ChangeFluidAmount), nameof(Gene_ChangeFluidAmount.PostRemove))]
	internal static class Patch_ChangeFluidAmount_PostRemove
	{
		// Replaces it. The rest of the original is a call to vanilla's PostAdd, which only redraws the pawn for genes with
		// graphics; these have none.
		private static bool Prefix(Gene_ChangeFluidAmount __instance)
		{
			if (!GeneticMasteryMod.Settings.cbFluidGenes)
			{
				return true;
			}
			FluidGeneMemory.TakeBack(__instance);
			return false;
		}
	}

	/// <summary>rjw-genes doesn't override ExposeData, so this patches vanilla's; every other gene is left alone.</summary>
	[HarmonyPatchCategory(HarmonyInit.CategoryFluidGenes)]
	[HarmonyPatch(typeof(Gene), nameof(Gene.ExposeData))]
	internal static class Patch_Gene_ExposeData
	{
		private static void Postfix(Gene __instance)
		{
			if (__instance is Gene_ChangeFluidAmount gene && GeneticMasteryMod.Settings.cbFluidGenes)
			{
				FluidGeneMemory.Expose(gene);
			}
		}
	}
}
