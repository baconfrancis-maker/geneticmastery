using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace GeneticMastery
{
	/// <summary>
	/// DNA rush (docs/DESIGN.md section 3): each rush adds one step of +25%, up to a maximum number of steps, for
	/// 25% of the cycle's price (spread over the rest of the cycle) or a growing child's DNA for one day (paid at once). In a cycle the steps speed it up (Patch_CycleSpeedFactor). For a child
	/// growing up inside they boost learning: vat learning (skill XP), and growth points worth 25% of what a child
	/// outside with a full learning need gets (vanilla vat children get none). Growth speed doesn't change.
	/// The steps belong to the occupant and end when they leave.
	/// </summary>
	public class CompDnaRush : ThingComp
	{
		/// <summary>Bonus per rush step: +25%.</summary>
		public const float StepBonus = 0.25f;

		private const int LearnInterval = 250;

		private static readonly Func<Pawn_AgeTracker, float, float> GrowthPointsPerDayAtLearningLevel =
			AccessTools.MethodDelegate<Func<Pawn_AgeTracker, float, float>>(
				AccessTools.Method(typeof(Pawn_AgeTracker), "GrowthPointsPerDayAtLearningLevel"));

		public static int MaxSteps => GeneticMasteryMod.Settings.rushMaxSteps;

		public int steps;

		/// <summary>Who the steps were bought for.</summary>
		private Pawn? rushed;

		private Building_GeneSculpter Sculpter => (Building_GeneSculpter)parent;

		/// <summary>The bonus of the steps bought so far, e.g. 0.5 for +50%.</summary>
		public float Bonus => steps * StepBonus;

		private Pawn? Occupant => Sculpter.Pod.Occupant ?? Sculpter.GrowingPawn;

		/// <summary>
		/// The running cycle takes the price of its rushes bit by bit. An extraction can't: it is there to fill an empty tank.
		/// It has no price either, so its rushes cost as much as a gene implant's.
		/// </summary>
		private bool AddsToCycle => Sculpter.Pod.Occupant != null && !Extracting;
		private bool Extracting => Sculpter.Pod.CurrentCycle is CompBiosculpterPod_ExtractDnaCycle;

		private int StepCost(Pawn occupant)
		{
			float price = AddsToCycle ? Sculpter.Pod.CyclePrice * StepBonus
				: GeneSculpting.PricePerDay(GeneSculpting.Complexity(occupant)) * (Extracting ? StepBonus : 1f);
			return Mathf.RoundToInt(price * GeneticMasteryMod.Settings.rushCostFactor);
		}

		private string? CantPay(int cost) => AddsToCycle ? null : Sculpter.Tank.TooLowReason(cost);

		private string KeyPrefix => Sculpter.GrowingPawn != null ? "GM_RushVat" : "GM_RushPod";

		private void Rush()
		{
			Pawn? occupant = Occupant;
			if (occupant == null || steps >= MaxSteps)
			{
				return;
			}
			int cost = StepCost(occupant);
			if (CantPay(cost) != null)
			{
				return;
			}
			if (AddsToCycle)
			{
				Sculpter.Pod.AddToPrice(cost);
			}
			else
			{
				Sculpter.Tank.ConsumeFuel(cost);
			}
			steps++;
			rushed = occupant;
			// Enough rushes before 13 earn the DNA-simulated backstories, given when the child turns 13.
			if (occupant == Sculpter.GrowingPawn && steps >= DNASimulation.RushesNeeded && occupant.DevelopmentalStage.Juvenile())
			{
				DNASimulation.Mark(occupant);
			}
		}

		public override void CompTick()
		{
			if (steps == 0)
			{
				return;
			}
			if (Occupant is not { } occupant || occupant != rushed)
			{
				steps = 0;
				rushed = null;
				return;
			}
			if (parent.IsHashIntervalTick(LearnInterval) && Sculpter.GrowingPawn == occupant && Sculpter.PowerOn)
			{
				BoostLearning(occupant, Bonus, LearnInterval);
			}
		}

		private static void BoostLearning(Pawn child, float bonus, int ticks)
		{
			float days = (float)ticks / GenDate.TicksPerDay;
			// Skills: vat learning fills up faster, so its XP comes more often.
			Hediff? learning = child.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.VatLearning);
			float perDay = learning?.def.CompProps<HediffCompProperties_SeverityPerDay>()?.severityPerDay ?? 0f;
			if (learning != null && perDay > 0f)
			{
				learning.Severity = Mathf.Min(learning.def.maxSeverity, learning.Severity + perDay * bonus * days);
			}
			// Growth points: a share of what the same stretch of childhood earns outside with a full learning need.
			Pawn_AgeTracker age = child.ageTracker;
			if (age.canGainGrowthPoints && child.DevelopmentalStage.Child())
			{
				float ageTicksPerTick = Building_GrowthVat.AgeTicksPerTickInGrowthVat
					* child.GetStatValue(StatDefOf.GrowthVatOccupantSpeed);
				float outsideAgeTicksPerTick = Mathf.Max(0.01f, age.ChildAgingMultiplier);
				age.growthPoints += GrowthPointsPerDayAtLearningLevel(age, 1f) * days
					* ageTicksPerTick / outsideAgeTicksPerTick * bonus;
			}
		}

		public override IEnumerable<Gizmo> CompGetGizmosExtra()
		{
			if (parent.Faction != Faction.OfPlayer || Occupant is not { } occupant || !GeneSculpting.ColonyFollowsMeme())
			{
				yield break;
			}
			int cost = StepCost(occupant);
			string payment = (AddsToCycle ? "GM_RushPaidOverCycle" : "GM_RushPaidNow").Translate(cost, Mathf.FloorToInt(Sculpter.Tank.Fuel));
			var command = new Command_Action
			{
				defaultLabel = (KeyPrefix + "Label").Translate(Mathf.RoundToInt(StepBonus * 100f)),
				defaultDesc = (KeyPrefix + "Desc").Translate(payment,
					Mathf.RoundToInt(Bonus * 100f), Mathf.RoundToInt(MaxSteps * StepBonus * 100f)),
				icon = ThingDefOf.Xenogerm.uiIcon,
				action = Rush,
			};
			string? reason = steps >= MaxSteps
				? "GM_RushMaxed".Translate(Mathf.RoundToInt(Bonus * 100f))
				: CantPay(cost);
			if (reason != null)
			{
				command.Disable(reason);
			}
			yield return command;
		}

		public override string? CompInspectStringExtra() =>
			steps > 0 && Occupant != null ? (KeyPrefix + "Inspect").Translate(Mathf.RoundToInt(Bonus * 100f)).Resolve() : null;

		public override void PostExposeData()
		{
			Scribe_Values.Look(ref steps, "gmRushSteps", 0);
			Scribe_References.Look(ref rushed, "gmRushedPawn");
		}
	}
}
