using System.Collections.Generic;
using Cumpilation.Common;
using RimWorld;
using Verse;

namespace GeneticMastery
{
	/// <summary>
	/// The "virile" effect, shared by the gene and the drug hypervirility: blue balls (Cumpilation, x1 to x4 cum) fill
	/// <c>virileSpeed</c> times as fast, and drained (which pauses blue balls and cuts the cum) wears off as much faster.
	/// Only speeds up what Cumpilation does already, with the rates from its own defs, so its "oscillation" setting and its
	/// blocking rules keep working. Never touches the fluid multiplier.
	/// </summary>
	public static class Virility
	{
		public const int Interval = 250;
		private const float TicksPerDay = 60000f;

		public static void Tick(Pawn pawn, int delta)
		{
			float extra = GeneticMasteryMod.Settings.virileSpeed - 1f;
			if (extra <= 0f || !pawn.IsHashIntervalTick(Interval, delta) || pawn.Dead || !pawn.ageTracker.Adult)
			{
				return;
			}
			HediffSet set = pawn.health.hediffSet;
			Hediff? drained = set.GetFirstHediffOfDef(Cumpilation.DefOfs.Cumpilation_Drained);
			if (drained?.TryGetComp<HediffComp_SeverityPerDay>() is { } recovery)
			{
				// Negative; the hediff removes itself at 0.
				drained.Severity += recovery.SeverityChangePerDay() / TicksPerDay * Interval * extra;
			}
			Hediff? blueBalls = set.GetFirstHediffOfDef(Cumpilation.DefOfs.Cumpilation_BlueBalls);
			if (blueBalls != null && pawn.Spawned && Cumpilation.Settings.EnableOscillationMechanics)
			{
				blueBalls.Severity += FillPerTick(pawn, set.hediffs) * Interval * extra;
			}
		}

		/// <summary>Cumpilation's own rate, summed over the parts that fill blue balls. 0 while something (drained) blocks it.</summary>
		private static float FillPerTick(Pawn pawn, List<Hediff> hediffs)
		{
			float rate = 0f;
			foreach (Hediff hediff in hediffs)
			{
				if (hediff.TryGetComp<HediffComp_SpawnOtherHediffOverTime>() is { } fill
					&& fill.Props.hediff == Cumpilation.DefOfs.Cumpilation_BlueBalls && fill.Props.IsValidPawn(pawn))
				{
					float increase = fill.Props.scaleWithHediffSeverity ? hediff.Severity * fill.Props.severityIncrease : fill.Props.severityIncrease;
					rate += increase * fill.Props.applicationChance / fill.Props.tickInterval;
				}
			}
			return rate;
		}
	}

	/// <summary>The gene "virile" (GM_RisingYield). Class and defName are from its first version; both are written in saves.</summary>
	public class Gene_RisingYield : Gene
	{
		public override void TickInterval(int delta)
		{
			base.TickInterval(delta);
			if (Active)
			{
				Virility.Tick(pawn, delta);
			}
		}
	}

	/// <summary>
	/// Nobody but the player's colony has hypervirility. The def is untradeable; this also takes it off vanilla's list for
	/// random goods and stockpiles, which doesn't look at tradeability. The list is built before static constructors run.
	/// </summary>
	[StaticConstructorOnStartup]
	internal static class SecretDrug
	{
		static SecretDrug() => ThingSetMakerUtility.allGeneratableItems.Remove(GMDefOf.GM_HypervirilityDrug);
	}

	public class HediffCompProperties_Virile : HediffCompProperties
	{
		public HediffCompProperties_Virile() => compClass = typeof(HediffComp_Virile);
	}

	/// <summary>The drug hypervirility: the same effect as the gene. Adds to an active gene: x4 and x4 make x7.</summary>
	public class HediffComp_Virile : HediffComp
	{
		public override void CompPostTickInterval(ref float severityAdjustment, int delta)
		{
			Virility.Tick(Pawn, delta);
		}
	}
}
