using HarmonyLib;
using RimWorld;
using Verse;

namespace GeneticMastery.Quirks
{
	[StaticConstructorOnStartup]
	internal static class HarmonyInit
	{
		static HarmonyInit()
		{
			new Harmony("baconfrancis.geneticmastery.quirks").PatchAll(typeof(HarmonyInit).Assembly);
		}
	}

	/// <summary>Genes added or removed during play (xenogerms, implants, events).
	/// Private in 1.7 (public in 1.6), hence the string name.</summary>
	[HarmonyPatch(typeof(Pawn_GeneTracker), "Notify_GenesChanged")]
	internal static class Patch_Pawn_GeneTracker_Notify_GenesChanged
	{
		private static void Postfix(Pawn_GeneTracker __instance)
		{
			// Skip mid-generation calls; the GeneratePawn postfix below handles new pawns once they're complete.
			if (__instance.pawn?.story != null)
			{
				GeneQuirkGranter.TryGrant(__instance.pawn);
			}
		}
	}

	/// <summary>Newly generated pawns, after genes, traits and orientation are all set.</summary>
	[HarmonyPatch(typeof(PawnGenerator), nameof(PawnGenerator.GeneratePawn), typeof(PawnGenerationRequest))]
	internal static class Patch_PawnGenerator_GeneratePawn
	{
		private static void Postfix(Pawn __result)
		{
			GeneQuirkGranter.TryGrant(__result);
		}
	}

	/// <summary>Pawns that already had such a gene before this mod was added (existing saves).</summary>
	[HarmonyPatch(typeof(Game), nameof(Game.FinalizeInit))]
	internal static class Patch_Game_FinalizeInit
	{
		private static void Postfix()
		{
			foreach (Pawn pawn in PawnsFinder.AllMapsWorldAndTemporary_Alive)
			{
				GeneQuirkGranter.TryGrant(pawn);
			}
		}
	}
}
