using RimWorld;
using Verse;

namespace GeneticMastery
{
	[DefOf]
	public static class GMDefOf
	{
		public static StatDef GM_CumNutritionFactor = null!;
		public static StatDef GM_NonCumNutritionFactor = null!;
		public static StatDef GM_StuffedNutritionPerHour = null!;

		// From Cumpilation (a hard dependency).
		public static ThingDef Cumpilation_Cum = null!;

		static GMDefOf()
		{
			DefOfHelper.EnsureInitializedInCtor(typeof(GMDefOf));
		}
	}
}
