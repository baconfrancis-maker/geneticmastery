using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace GeneticMastery
{
	/// <summary>
	/// DNA-simulated backstories (docs/DESIGN.md): a child who got enough cum rushes in a growth vat is marked with the
	/// hidden GM_DNASimulated hediff. At 13, after vanilla gives a vat-grown colonist "vatgrown child" + "colonist", we
	/// swap in our childhood and adulthood instead and apply their skill gains (vanilla only applies backstory skill gains
	/// when a pawn is generated).
	/// </summary>
	public static class DNASimulation
	{
		/// <summary>Rushes a vat child needs for the backstories: the amount that maxes their birthday choices.</summary>
		public const int RushesNeeded = 4;

		/// <summary>Vanilla's vat-grown childhood category (LifeStageWorker_HumanlikeAdult.VatgrowBackstoryFilter).</summary>
		private const string VatGrownCategory = "VatGrown";

		public static void Mark(Pawn pawn)
		{
			if (!pawn.health.hediffSet.HasHediff(GMDefOf.GM_DNASimulated))
			{
				pawn.health.AddHediff(GMDefOf.GM_DNASimulated);
			}
		}

		/// <summary>Called when a colonist turns 13 and vanilla has just picked their backstories.</summary>
		public static void TryApplyBackstories(Pawn pawn)
		{
			Hediff? mark = pawn.health?.hediffSet.GetFirstHediffOfDef(GMDefOf.GM_DNASimulated);
			if (mark == null || pawn.story == null)
			{
				return;
			}
			pawn.health!.RemoveHediff(mark);
			// Only for a childhood vanilla counts as vat-grown (over ~20 days of aging in a vat).
			if (pawn.story.Childhood?.spawnCategories?.Contains(VatGrownCategory) != true)
			{
				return;
			}
			pawn.story.Childhood = GMDefOf.GM_DNASimulatedChild;
			ApplySkillGains(pawn, GMDefOf.GM_DNASimulatedChild);
			pawn.story.Adulthood = GMDefOf.GM_DNASimulatedAdult;
			ApplySkillGains(pawn, GMDefOf.GM_DNASimulatedAdult);
			pawn.Notify_DisabledWorkTypesChanged();
		}

		private static void ApplySkillGains(Pawn pawn, BackstoryDef backstory)
		{
			if (pawn.skills == null || backstory.skillGains == null)
			{
				return;
			}
			foreach (SkillGain gain in backstory.skillGains)
			{
				SkillRecord? record = pawn.skills.GetSkill(gain.skill);
				if (record != null && !record.TotallyDisabled)
				{
					record.Level = Mathf.Clamp(record.Level + gain.amount, SkillRecord.MinLevel, SkillRecord.MaxLevel);
				}
			}
		}
	}

	/// <summary>Adds +4 Sex to both backstories when RJW Sexperience's Sex skill is loaded (a soft dependency).</summary>
	[StaticConstructorOnStartup]
	internal static class DNASimulationSexSkill
	{
		private const int SexGain = 4;

		static DNASimulationSexSkill()
		{
			SkillDef? sex = DefDatabase<SkillDef>.GetNamedSilentFail("Sex");
			if (sex == null)
			{
				return;
			}
			foreach (BackstoryDef backstory in new[] { GMDefOf.GM_DNASimulatedChild, GMDefOf.GM_DNASimulatedAdult })
			{
				backstory.skillGains ??= new List<SkillGain>();
				if (!backstory.skillGains.Exists(g => g.skill == sex))
				{
					backstory.skillGains.Add(new SkillGain { skill = sex, amount = SexGain });
				}
			}
		}
	}

	/// <summary>Turning 13: vanilla picks the childhood and adulthood here; we may replace them right after.</summary>
	[HarmonyPatch(typeof(LifeStageWorker_HumanlikeAdult), nameof(LifeStageWorker_HumanlikeAdult.Notify_LifeStageStarted))]
	internal static class Patch_LifeStageWorker_HumanlikeAdult_Notify_LifeStageStarted
	{
		private static void Postfix(Pawn pawn, LifeStageDef previousLifeStage)
		{
			if (previousLifeStage != null && previousLifeStage.developmentalStage.Juvenile() && pawn.IsColonist)
			{
				DNASimulation.TryApplyBackstories(pawn);
			}
		}
	}
}
