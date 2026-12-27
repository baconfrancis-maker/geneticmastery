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

		public static MemeDef GM_GeneticMastery = null!;
		public static JobDef GM_ImplantGenepack = null!;
		public static ThingDef GM_GeneSculpter = null!;
		public static ThingDef GM_ShuttleWreckage = null!;
		public static ThingDef GM_HypervirilityDrug = null!;

		// Vanilla
		public static ThingDef ShipChunkIncoming_SmallExplosion = null!;

		// DNA-simulated vat children (DNASimulation.cs).
		public static HediffDef GM_DNASimulated = null!;
		public static BackstoryDef GM_DNASimulatedChild = null!;
		public static BackstoryDef GM_DNASimulatedAdult = null!;

		// Ideology (a hard dependency).
		public static ThingDef BiosculpterPod = null!;

		static GMDefOf()
		{
			DefOfHelper.EnsureInitializedInCtor(typeof(GMDefOf));
		}
	}
}
