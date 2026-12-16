using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using rjw;
using Verse;

namespace GeneticMastery
{
	/// <summary>
	/// Shows a sex part's fluid multipliers in its info card (docs/DESIGN.md). RJW keeps them on the part (they move with
	/// it on transplant) but only shows them in dev mode or a tooltip. Read-only: we never change them.
	/// </summary>
	internal static class FluidStats
	{
		internal static string Times(float value) => "x" + value.ToString("0.00");

		/// <summary>Info card of a part on a pawn (health tab, "i" button).</summary>
		internal static IEnumerable<StatDrawEntry> ForHediff(IEnumerable<StatDrawEntry> rows, HediffComp_SexPart part)
		{
			foreach (StatDrawEntry row in rows)
			{
				yield return row;
			}
			if (part.Fluid == null || part.partFluidMultiplier < 0f)
			{
				yield break;
			}
			// RJW numbers its own rows down from 5000 and shows the highest first: ours go after its fluid rows.
			yield return new StatDrawEntry(RJWStatCategoryDefOf.GenitalStats, "GM_StatPartFluidMultiplier".Translate(),
				Times(part.partFluidMultiplier), "GM_StatPartFluidMultiplierDesc".Translate(), 4000);
			yield return new StatDrawEntry(RJWStatCategoryDefOf.GenitalStats, "GM_StatTotalFluidMultiplier".Translate(),
				Times(part.FluidMultiplier), "GM_StatTotalFluidMultiplierDesc".Translate(), 3999);
		}

		/// <summary>Info card of a removed part (the item).</summary>
		internal static IEnumerable<StatDrawEntry> ForThing(IEnumerable<StatDrawEntry> rows, CompThingBodyPart part)
		{
			foreach (StatDrawEntry row in rows)
			{
				yield return row;
			}
			if (part.fluid == null || !part.partFluidMultiplier.HasValue)
			{
				yield break;
			}
			yield return new StatDrawEntry(StatCategoryDefOf.Implant, "GM_StatPartFluidMultiplier".Translate(),
				Times(part.partFluidMultiplier.Value), "GM_StatPartFluidMultiplierDesc".Translate(),
				StatDisplayOrder.Thing_BodyPartEfficiency + 9);
		}
	}

	[HarmonyPatch(typeof(HediffComp_SexPart), nameof(HediffComp_SexPart.SpecialDisplayStats))]
	internal static class Patch_HediffComp_SexPart_SpecialDisplayStats
	{
		private static void Postfix(HediffComp_SexPart __instance, ref IEnumerable<StatDrawEntry> __result)
		{
			__result = FluidStats.ForHediff(__result, __instance);
		}
	}

	[HarmonyPatch(typeof(CompThingBodyPart), nameof(CompThingBodyPart.SpecialDisplayStats))]
	internal static class Patch_CompThingBodyPart_SpecialDisplayStats
	{
		private static void Postfix(CompThingBodyPart __instance, ref IEnumerable<StatDrawEntry> __result)
		{
			__result = FluidStats.ForThing(__result, __instance);
		}
	}
}
