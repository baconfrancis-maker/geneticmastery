using System;
using System.Collections.Generic;
using System.Reflection;
using Cumpilation.Common;
using HarmonyLib;
using rjw;
using UnityEngine;
using Verse;

namespace GeneticMastery
{
	/// <summary>
	/// "Huge balls" (defName GM_RisingYield, its first name, kept for saves): once a day, an adult carrier's penis gets a higher fluid multiplier, up to a maximum (settings).
	/// The gain is written to the part and never taken back, so unlike genes that multiply once when added it moves with a
	/// transplanted part, and a new part simply starts growing from its own value.
	/// </summary>
	public class Gene_RisingYield : Gene
	{
		private const int TicksPerDay = 60000;

		/// <summary>
		/// Integrations: what the pawn's active fluid genes multiply into a penis. Left out of the growth and its maximum,
		/// so this gene adds its full share whichever gene came first.
		/// </summary>
		public static readonly List<Func<Pawn, float>> FluidGeneFactors = new List<Func<Pawn, float>>();

		public override void TickInterval(int delta)
		{
			base.TickInterval(delta);
			if (!Active || !pawn.IsHashIntervalTick(TicksPerDay, delta) || pawn.Dead || !pawn.ageTracker.Adult)
			{
				return;
			}
			float current = CurrentOscillation(pawn);
			foreach (Func<Pawn, float> factor in FluidGeneFactors)
			{
				current *= factor(pawn);
			}
			if (current <= 0f)
			{
				return;
			}
			foreach (Hediff hediff in pawn.health.hediffSet.hediffs)
			{
				if (hediff is ISexPartHediff part && Genital_Helper.is_penis(hediff))
				{
					HediffComp_SexPart comp = part.GetPartComp();
					comp.partFluidMultiplier = Grown(comp.partFluidMultiplier / current,
						GeneticMasteryMod.Settings.yieldPerDay, GeneticMasteryMod.Settings.yieldMax) * current;
				}
			}
		}

		/// <summary>One day's growth. Never lowers a part that is over the maximum already.</summary>
		public static float Grown(float multiplier, float perDay, float max) =>
			multiplier >= max ? multiplier : Mathf.Min(max, multiplier + perDay);

		private static readonly FieldInfo? LastMultiplier =
			AccessTools.Field(typeof(HediffComp_ChangeFluidfactorBasedOnSeverity), "lastMultiplier");

		/// <summary>
		/// What Cumpilation's blue balls and drained currently multiply into the part (they divide it out again later), so
		/// the growth and its maximum count for the part's own value.
		/// </summary>
		private static float CurrentOscillation(Pawn pawn)
		{
			float product = 1f;
			foreach (Hediff hediff in pawn.health.hediffSet.hediffs)
			{
				if (hediff.TryGetComp<HediffComp_ChangeFluidfactorBasedOnSeverity>() is { } comp
					&& LastMultiplier?.GetValue(comp) is float last && last > 0f)
				{
					product *= last;
				}
			}
			return product;
		}
	}
}
