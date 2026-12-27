using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using rjw;
using Verse;

namespace GeneticMastery
{
	/// <summary>
	/// Shows a sex part's fluid multipliers in its info card (docs/DESIGN.md): the part's own (moves with it on transplant,
	/// RJW only shows it in dev mode or a tooltip), the pawn's (PawnFluid) and the total. Read-only.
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
			yield return new StatDrawEntry(RJWStatCategoryDefOf.GenitalStats, "GM_StatPawnFluidMultiplier".Translate(),
				Times(PawnFluid.Factor(part.Pawn, part.parent)), "GM_StatPawnFluidMultiplierDesc".Translate(), 3999);
			yield return new StatDrawEntry(RJWStatCategoryDefOf.GenitalStats, "GM_StatTotalFluidMultiplier".Translate(),
				Times(part.FluidMultiplier), "GM_StatTotalFluidMultiplierDesc".Translate(), 3998);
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

	/// <summary>
	/// RJW's artificial parts (bionic, hydraulic, archotech...) are vanilla Hediff_AddedPart, which never asks its comps
	/// for info card rows: only RJW's HediffWithCompDesc (natural parts) does. So their card shows neither RJW's part rows
	/// nor ours. Ask the comps here, the way HediffWithCompDesc does. Skipped if RJW ever gives the class its own override.
	/// </summary>
	[HarmonyPatch]
	internal static class Patch_ArtificialSexPart_SpecialDisplayStats
	{
		private static MethodBase TargetMethod() =>
			AccessTools.Method(typeof(Hediff_ArtificialSexPart), nameof(Hediff.SpecialDisplayStats), new[] { typeof(StatRequest) });

		private static bool Prepare() => TargetMethod()?.DeclaringType?.Assembly != typeof(Hediff_ArtificialSexPart).Assembly;

		private static void Postfix(Hediff __instance, StatRequest req, ref IEnumerable<StatDrawEntry> __result)
		{
			if (__instance is Hediff_ArtificialSexPart part)
			{
				__result = WithCompRows(__result, part, req);
			}
		}

		private static IEnumerable<StatDrawEntry> WithCompRows(IEnumerable<StatDrawEntry> rows, HediffWithComps hediff, StatRequest req)
		{
			foreach (StatDrawEntry row in rows)
			{
				yield return row;
			}
			if (hediff.comps == null)
			{
				yield break;
			}
			foreach (HediffComp comp in hediff.comps)
			{
				if (comp is HediffCompDesc desc)
				{
					foreach (StatDrawEntry row in desc.SpecialDisplayStats(req))
					{
						yield return row;
					}
				}
			}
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
