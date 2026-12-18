using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace GeneticMastery
{
	/// <summary>
	/// Vanilla bug: <c>PawnBioAndNameGenerator.GiveAppropriateBioAndNameTo</c> gives a pre-made ("solid") character 25% of
	/// the time before it looks at the pawn kind's <c>fixedChildBackstories</c>/<c>fixedAdultBackstories</c> (its guard
	/// checks for babies instead). Creepjoiners avoid it with <c>OnlyUseForcedBackstories</c>; a starting pawn kind
	/// can't. Here: if a fixed backstory was skipped, put it in, and re-roll the other slot the normal way so it fits.
	/// Runs before traits and skills are generated, so the backstory's forced traits and skill gains still apply.
	/// </summary>
	[HarmonyPatch(typeof(PawnBioAndNameGenerator), nameof(PawnBioAndNameGenerator.GiveAppropriateBioAndNameTo))]
	internal static class Patch_PawnBioAndNameGenerator_FixedBackstories
	{
		private static void Postfix(Pawn pawn, FactionDef factionType, PawnGenerationRequest request)
		{
			PawnKindDef? kind = pawn.kindDef;
			Pawn_StoryTracker? story = pawn.story;
			if (kind == null || story == null || request.ForceNoBackstory || pawn.DevelopmentalStage.Baby())
			{
				return;
			}
			List<BackstoryDef> fixedChild = kind.fixedChildBackstories;
			List<BackstoryDef> fixedAdult = kind.fixedAdultBackstories;
			bool childSkipped = fixedChild.Count > 0 && !fixedChild.Contains(story.Childhood);
			bool adultSkipped = fixedAdult.Count > 0 && story.Adulthood != null && !fixedAdult.Contains(story.Adulthood);
			if (!childSkipped && !adultSkipped)
			{
				return;
			}
			if (childSkipped)
			{
				story.Childhood = fixedChild.RandomElement();
			}
			if (story.Adulthood != null)
			{
				if (fixedAdult.Count > 0)
				{
					story.Adulthood = fixedAdult.RandomElement();
				}
				else
				{
					// The pre-made character's adulthood ignored the kind's filters (and may not fit the new childhood).
					PawnBioAndNameGenerator.FillBackstorySlotShuffled(pawn, BackstorySlot.Adulthood, FiltersFor(pawn, factionType), factionType);
				}
			}
			if (adultSkipped && !childSkipped && fixedChild.Count == 0)
			{
				PawnBioAndNameGenerator.FillBackstorySlotShuffled(pawn, BackstorySlot.Childhood, FiltersFor(pawn, factionType), factionType, BackstorySlot.Adulthood);
			}
		}

		/// <summary>The kind's and faction's backstory filters (private in vanilla).</summary>
		private static readonly System.Func<Pawn, FactionDef, List<BackstoryCategoryFilter>> FiltersFor =
			AccessTools.MethodDelegate<System.Func<Pawn, FactionDef, List<BackstoryCategoryFilter>>>(
				AccessTools.Method(typeof(PawnBioAndNameGenerator), "GetBackstoryCategoryFiltersFor"));
	}
}
