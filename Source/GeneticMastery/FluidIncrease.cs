using System;
using System.Collections.Generic;
using System.Linq;
using Cumpilation.Fluids;
using HarmonyLib;
using rjw;
using UnityEngine;
using Verse;

namespace GeneticMastery
{
	/// <summary>
	/// BALANCE, PATCH ON CUMPILATION (Comp_BiosculpterPod_FluidIncreaseCycle.CycleCompleted), replaces: the cycle gives a
	/// number of days (setting, 10) of what rjw-genes' evergrowth does to a part's fluid, with evergrowth's own limit,
	/// whether or not the pawn has that gene. Upstream: x1.3 per cycle without end. Breasts and the like, which evergrowth
	/// doesn't grow, keep upstream's factor.
	/// </summary>
	public static class FluidIncrease
	{
		public const string Category = "GM.CumBalance.FluidIncrease";

		// Hard-coded in rjw-genes' Gene_EvergrowingGenitalia.
		public const float PenisGrowthPerDay = 1.05f;
		public const float VaginaGrowthPerDay = 1.025f;
		public const float PenisLimit = 100f;

		/// <summary>A penis's own multiplier after this many days of evergrowth. Never lowers one over the limit.</summary>
		public static float GrowPenis(float multiplier, float days) =>
			multiplier >= PenisLimit ? multiplier : Math.Min(PenisLimit, multiplier * Mathf.Pow(PenisGrowthPerDay, days));

		private static IEnumerable<Hediff> FluidParts(Pawn pawn) => Genital_Helper.get_AllPartsHediffList(pawn)
			.Where(h => h is ISexPartHediff part && part.GetPartComp()?.Fluid != null);

		internal static void Apply(Pawn pawn, float otherFactor)
		{
			float days = GeneticMasteryMod.Settings.fluidIncreaseDays;
			foreach (Hediff part in FluidParts(pawn).ToList())
			{
				HediffComp_SexPart comp = ((ISexPartHediff)part).GetPartComp();
				if (Genital_Helper.is_penis(part))
				{
					comp.partFluidMultiplier = GrowPenis(comp.partFluidMultiplier, days);
				}
				else if (Genital_Helper.is_vagina(part))
				{
					comp.partFluidMultiplier *= Mathf.Pow(VaginaGrowthPerDay, days);
				}
				else
				{
					comp.partFluidMultiplier *= otherFactor;
				}
				pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(Cumpilation.DefOfs.Cumpilation_Juiced_Up);
			}
		}

		/// <summary>Every penis is at the limit and there is no vagina to grow: the cycle would do nothing worth its price.</summary>
		public static bool AtLimit(Pawn pawn)
		{
			bool any = false;
			foreach (Hediff part in FluidParts(pawn))
			{
				if (Genital_Helper.is_vagina(part)
					|| (Genital_Helper.is_penis(part) && ((ISexPartHediff)part).GetPartComp().partFluidMultiplier < PenisLimit))
				{
					return false;
				}
				any |= Genital_Helper.is_penis(part);
			}
			return any;
		}
	}

	[HarmonyPatchCategory(FluidIncrease.Category)]
	[HarmonyPatch(typeof(Comp_BiosculpterPod_FluidIncreaseCycle), nameof(Comp_BiosculpterPod_FluidIncreaseCycle.CycleCompleted))]
	internal static class Patch_FluidIncreaseCycle_CycleCompleted
	{
		private static bool Prefix(Comp_BiosculpterPod_FluidIncreaseCycle __instance, Pawn occupant)
		{
			// Upstream does nothing for minors either.
			if (occupant.ageTracker.Adult)
			{
				FluidIncrease.Apply(occupant, __instance.Props.increaseFactor);
			}
			return false;
		}
	}
}
