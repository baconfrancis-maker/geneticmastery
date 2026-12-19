using HarmonyLib;
using RimWorld;
using Verse;

namespace GeneticMastery
{
	[StaticConstructorOnStartup]
	internal static class HarmonyInit
	{
		static HarmonyInit()
		{
			var harmony = new Harmony("baconfrancis.geneticmastery");
			harmony.PatchAllUncategorized(typeof(HarmonyInit).Assembly);
			// Patches on other mods (cum balance) have categories and are applied one by one.
			CumBalance.PatchAll(harmony);
		}
	}

	/// <summary>
	/// Scales the nutrition a pawn gets from food by GM_CumNutritionFactor (cum) or GM_NonCumNutritionFactor
	/// (everything else). This also steers food choice, since the game picks food partly by nutrition.
	/// </summary>
	[HarmonyPatch(typeof(FoodUtility), nameof(FoodUtility.NutritionForEater))]
	internal static class Patch_FoodUtility_NutritionForEater
	{
		// The game calls this for every food candidate during food searches: cache the stat briefly.
		private const int StatCacheTicks = 250;

		private static void Postfix(ref float __result, Pawn eater, Thing food)
		{
			if (eater == null || food == null)
			{
				return;
			}
			StatDef stat = food.def == GMDefOf.Cumpilation_Cum
				? GMDefOf.GM_CumNutritionFactor
				: GMDefOf.GM_NonCumNutritionFactor;
			__result *= eater.GetStatValue(stat, true, StatCacheTicks);
		}
	}

	/// <summary>Patched onto Cumpilation's cumstuffed hediff. Feeds the pawn by its GM_StuffedNutritionPerHour stat.</summary>
	public class HediffCompProperties_StuffedNutrition : HediffCompProperties
	{
		public HediffCompProperties_StuffedNutrition()
		{
			compClass = typeof(HediffComp_StuffedNutrition);
		}
	}

	public class HediffComp_StuffedNutrition : HediffComp
	{
		public override void CompPostTickInterval(ref float severityAdjustment, int delta)
		{
			Need_Food? food = Pawn.needs?.food;
			if (food == null)
			{
				return;
			}
			float perHour = Pawn.GetStatValue(GMDefOf.GM_StuffedNutritionPerHour, true, GenDate.TicksPerHour);
			if (perHour > 0f)
			{
				food.CurLevel += perHour * delta / GenDate.TicksPerHour;
			}
		}
	}
}
