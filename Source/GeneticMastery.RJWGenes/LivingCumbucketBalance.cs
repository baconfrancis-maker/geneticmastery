using System;
using CumpilationPatcher;
using Cumpilation.Common;
using Cumpilation.Cumflation;
using HarmonyLib;
using rjw;
using RimWorld;
using Verse;

namespace GeneticMastery.RJWGenes
{
	[StaticConstructorOnStartup]
	internal static class HarmonyInit
	{
		public const string CategoryLivingCumbucket = "GM.CumBalance.LivingCumbucket";
		public const string CategoryFluidGenes = "GM.CumBalance.FluidGenes";

		static HarmonyInit()
		{
			var harmony = new Harmony("baconfrancis.geneticmastery.rjwgenes");
			FluidReset.ReapplyGenes.Add(FluidGenes.Reapply);
			Gene_RisingYield.FluidGeneFactors.Add(FluidGenes.Factor);
			CumBalance.TryPatchCategory(harmony, typeof(HarmonyInit).Assembly, CategoryLivingCumbucket);
			CumBalance.TryPatchCategory(harmony, typeof(HarmonyInit).Assembly, CategoryFluidGenes);
		}
	}

	/// <summary>
	/// FIX 4a, PATCH ON RJW GENES (CumpilationPatcher.Patch_ProcessingCumbucket.PostFix, rjw-genes' Cumpilation
	/// add-on): the living cumbucket spits out severity x 1.5 cum, then lowers its severity by <c>stacks / 50</c>,
	/// an integer division that is 0 below 50 cum, so it practically never empties. In reservoir mode it also
	/// spawns the whole remainder in each pile instead of at most a stack. Same output and the same rate here
	/// (50 cum per severity, upstream's number), with real division and piles of at most a stack.
	/// Remove when rjw-genes divides by 50f.
	/// </summary>
	[HarmonyPatchCategory(HarmonyInit.CategoryLivingCumbucket)]
	[HarmonyPatch]
	internal static class Patch_Patch_ProcessingCumbucket_PostFix
	{
		// Internal class upstream, hence by name. Null (renamed upstream) makes Harmony throw; TryPatchCategory
		// then logs a warning and leaves this fix off.
		private static System.Reflection.MethodBase TargetMethod()
			=> AccessTools.Method("CumpilationPatcher.Patch_ProcessingCumbucket:PostFix");

		/// <summary>Upstream's rate: severity removed per cum spawned is 1/50.</summary>
		private const float CumPerSeverity = 50f;
		/// <summary>Upstream's cap on one spit below reservoir mode.</summary>
		private const int NormalMaxStacks = 75;
		private const float ReservoirSeverity = 10f;

		private static bool Prefix(Pawn pawn, IntVec3 cell, Map map)
		{
			if (!GeneticMasteryMod.Settings.cbLivingCumbucket)
			{
				return true;
			}
			Hediff? hediff = pawn?.health?.hediffSet?.GetFirstHediffOfDef(RJW_Genes.HediffDefOf.rjw_genes_filled_living_cumbucket);
			ThingDef cum = Cumpilation.DefOfs.Cumpilation_Cum;
			if (hediff == null || map == null || cum == null)
			{
				return false;
			}
			int stacks = Math.Max(1, (int)(hediff.Severity * 1.5f));
			if (hediff.Severity <= ReservoirSeverity)
			{
				stacks = Math.Min(stacks, NormalMaxStacks);
			}
			for (int left = stacks; left > 0;)
			{
				Thing thing = ThingMaker.MakeThing(cum);
				thing.stackCount = Math.Min(left, Math.Max(1, cum.stackLimit));
				left -= thing.stackCount;
				GenPlace.TryPlaceThing(thing, cell, map, ThingPlaceMode.Near);
			}
			hediff.Severity -= stacks / CumPerSeverity;
			return false;
		}
	}

	/// <summary>
	/// FIX 4b, PATCH ON RJW GENES (CumpilationPatcher.Patch_LivingCumbucket_StackHediff.PostFix, a postfix on
	/// rjw.SexUtility.SatisfyPersonal): RJW calls SatisfyPersonal once per orgasm, for the pawn who came. Upstream
	/// fills a living cumbucket from its partner on either pawn's orgasm, so the bucket is also filled when it
	/// comes itself, from cum its partner never gave. Here only the partner of the pawn who came is filled, with
	/// that pawn's cum; the filling itself is upstream's (StackUpLivingCumbucket).
	/// Remove when rjw-genes fills only from the pawn who came.
	/// </summary>
	[HarmonyPatchCategory(HarmonyInit.CategoryLivingCumbucket)]
	[HarmonyPatch(typeof(Patch_LivingCumbucket_StackHediff), nameof(Patch_LivingCumbucket_StackHediff.PostFix))]
	internal static class Patch_Patch_LivingCumbucket_StackHediff_PostFix
	{
		private static bool Prefix(SexProps props)
		{
			if (!GeneticMasteryMod.Settings.cbLivingCumbucket)
			{
				return true;
			}
			if (props?.pawn == null || !props.hasPartner())
			{
				return false;
			}
			if (!StuffingUtility.IsSexTypeThatCanCumstuff(props) && !CumflationUtility.IsSexTypeThatCanCumflate(props))
			{
				return false;
			}
			Pawn giver = props.pawn, bucket = props.partner;
			if (bucket.genes == null || !bucket.genes.HasActiveGene(RJW_Genes.GeneDefOf.rjw_genes_living_cumbucket))
			{
				return false;
			}
			ISexPartHediff? genital = FluidUtility.GetGenitalsWithFluids(giver, filterForShootsOnOrgasm: true).RandomElementWithFallback(null);
			HediffComp_SexPart? comp = genital?.GetPartComp();
			if (comp?.Fluid != null && comp.FluidAmount > 0f)
			{
				Patch_LivingCumbucket_StackHediff.StackUpLivingCumbucket(bucket, comp.FluidAmount, comp.Fluid, giver);
			}
			return false;
		}
	}
}
