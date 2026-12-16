using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace GeneticMastery
{
	/// <summary>The cum tank of a pod or vat: the refuelable comp that takes cum (another mod could add other fuel).</summary>
	public static class CumTank
	{
		public static CompRefuelable? Of(ThingWithComps building)
		{
			foreach (CompRefuelable comp in building.GetComps<CompRefuelable>())
			{
				if (comp.Props.fuelFilter.Allows(GMDefOf.Cumpilation_Cum))
				{
					return comp;
				}
			}
			return null;
		}

		/// <summary>Why the tank can't pay this cost, or null.</summary>
		public static string? TooLowReason(ThingWithComps building, int cost)
		{
			float have = Of(building)?.Fuel ?? 0f;
			return have + 0.01f < cost ? "GM_TankTooLow".Translate(cost, Mathf.FloorToInt(have)) : null;
		}

		public static void Pay(ThingWithComps building, int cost)
		{
			CompRefuelable? tank = Of(building);
			if (tank != null && cost > 0)
			{
				tank.ConsumeFuel(Mathf.Min(cost, tank.Fuel));
			}
		}
	}

	/// <summary>
	/// Cum rush (docs/DESIGN.md section 3), shared by the biosculpter pod and the growth vat: each rush pays a fixed amount
	/// of cum from the building's tank and adds one step of +25%, up to a maximum number of steps. The pod's steps speed
	/// up the running cycle; the vat's steps boost the learning of the child inside. Both reset when the occupant leaves.
	/// Only offered when the colony's primary ideoligion has the Genetic Mastery meme (or that requirement is off).
	/// </summary>
	public abstract class CompCumRushBase : ThingComp
	{
		/// <summary>Bonus per rush step: +25%.</summary>
		public const float StepBonus = 0.25f;

		public static int CumPerStep => GeneticMasteryMod.Settings.rushCumPerStep;
		public static int MaxSteps => GeneticMasteryMod.Settings.rushMaxSteps;

		/// <summary>Rush steps bought for the current cycle or occupant.</summary>
		public int steps;

		/// <summary>The bonus of the steps bought so far, e.g. 0.5 for +50%.</summary>
		public float Bonus => steps * StepBonus;

		public static bool ColonyFollowsMeme()
		{
			if (!GeneticMasteryMod.Settings.requireMeme)
			{
				return true;
			}
			Ideo? ideo = Faction.OfPlayer?.ideos?.PrimaryIdeo;
			return ideo != null && ideo.HasMeme(GMDefOf.GM_GeneticMastery);
		}

		/// <summary>Whether something in the building can be rushed right now.</summary>
		protected abstract bool CanRushNow { get; }

		/// <summary>Translation key prefix of the gizmo: Label, Desc (cost, tank, current bonus) and Inspect (bonus).</summary>
		protected abstract string KeyPrefix { get; }

		protected virtual void Notify_Rushed()
		{
		}

		private void Rush()
		{
			if (!CanRushNow || steps >= MaxSteps || CumTank.TooLowReason(parent, CumPerStep) != null)
			{
				return;
			}
			CumTank.Pay(parent, CumPerStep);
			steps++;
			Notify_Rushed();
		}

		public override IEnumerable<Gizmo> CompGetGizmosExtra()
		{
			if (parent.Faction != Faction.OfPlayer || !CanRushNow || CumTank.Of(parent) == null || !ColonyFollowsMeme())
			{
				yield break;
			}
			var command = new Command_Action
			{
				defaultLabel = (KeyPrefix + "Label").Translate(Mathf.RoundToInt(StepBonus * 100f)),
				defaultDesc = (KeyPrefix + "Desc").Translate(CumPerStep, Mathf.FloorToInt(CumTank.Of(parent)?.Fuel ?? 0f),
					Mathf.RoundToInt(Bonus * 100f), Mathf.RoundToInt(MaxSteps * StepBonus * 100f)),
				icon = GMDefOf.Cumpilation_Cum.uiIcon,
				action = Rush,
			};
			if (steps >= MaxSteps)
			{
				command.Disable("GM_RushMaxed".Translate(Mathf.RoundToInt(Bonus * 100f)));
			}
			else
			{
				string? reason = CumTank.TooLowReason(parent, CumPerStep);
				if (reason != null)
				{
					command.Disable(reason);
				}
			}
			yield return command;
		}

		public override string? CompInspectStringExtra() =>
			steps > 0 ? (KeyPrefix + "Inspect").Translate(Mathf.RoundToInt(Bonus * 100f)).Resolve() : null;
	}

	/// <summary>
	/// Cum rush on the biosculpter pod: while any cycle runs, vanilla or ours, each step makes the cycle 25% faster, on top
	/// of the pod's own speed factors (Patch_CompBiosculpterPod_CycleSpeedFactor). A rushed cycle glows milky white.
	/// </summary>
	public class CompCumRush : CompCumRushBase
	{
		/// <summary>Vanilla's private glow of a running cycle; it is coloured once, when it is made.</summary>
		private static readonly AccessTools.FieldRef<CompBiosculpterPod, Effecter> OperatingEffecter =
			AccessTools.FieldRefAccess<CompBiosculpterPod, Effecter>("operatingEffecter");

		private static readonly Action<CompBiosculpterPod, Effecter, Color> ColorizeEffecter =
			AccessTools.MethodDelegate<Action<CompBiosculpterPod, Effecter, Color>>(
				AccessTools.Method(typeof(CompBiosculpterPod), "ColorizeEffecter"));

		/// <summary>The glow of our gene cycles and of any rushed cycle (same as operatingColor in the pod patch).</summary>
		public static readonly Color MilkWhite = new Color(0.96f, 0.95f, 0.88f);

		private CompBiosculpterPod? Pod => parent.GetComp<CompBiosculpterPod>();

		public bool Rushed => steps > 0;

		protected override bool CanRushNow => Pod?.State == BiosculpterPodState.Occupied;

		protected override string KeyPrefix => "GM_RushPod";

		protected override void Notify_Rushed()
		{
			if (steps != 1 || Pod is not CompBiosculpterPod pod)
			{
				return;
			}
			// Recolour the glow that is already there; the ColorizeEffecter prefix keeps it white when it is remade.
			Effecter? glow = OperatingEffecter(pod);
			if (glow != null)
			{
				ColorizeEffecter(pod, glow, MilkWhite);
			}
		}

		public override void CompTick()
		{
			if (steps > 0 && Pod?.State != BiosculpterPodState.Occupied)
			{
				steps = 0;
			}
		}

		public override void PostExposeData()
		{
			Scribe_Values.Look(ref steps, "gmCumRushSteps", 0);
		}
	}

	/// <summary>
	/// Cum rush on the growth vat: the vat runs a simulated world built from the DNA in the cum, and the child inside lives
	/// and learns in it. Each step adds 25% vat learning (skill XP) and growth points worth 25% of what a child growing up
	/// outside with a full learning need would get (vanilla vat children get none). It does not change growth speed.
	/// The steps stay with the child until they leave the vat.
	/// </summary>
	public class CompGrowthVatCumRush : CompCumRushBase
	{
		private const int Interval = 250;

		private static readonly Func<Pawn_AgeTracker, float, float> GrowthPointsPerDayAtLearningLevel =
			AccessTools.MethodDelegate<Func<Pawn_AgeTracker, float, float>>(
				AccessTools.Method(typeof(Pawn_AgeTracker), "GrowthPointsPerDayAtLearningLevel"));

		/// <summary>The child the steps were bought for.</summary>
		private Pawn? boosted;

		private Building_GrowthVat? Vat => parent as Building_GrowthVat;

		/// <summary>The pawn growing in the vat (not an embryo), if any.</summary>
		private Pawn? Occupant
		{
			get
			{
				Building_GrowthVat? vat = Vat;
				Pawn? pawn = vat?.SelectedPawn;
				return pawn != null && vat!.innerContainer.Contains(pawn) ? pawn : null;
			}
		}

		protected override bool CanRushNow => Occupant != null;

		protected override string KeyPrefix => "GM_RushVat";

		protected override void Notify_Rushed()
		{
			boosted = Occupant;
			// Enough rushes before 13 earn the DNA-simulated backstories, given when the child turns 13.
			if (boosted != null && steps >= DNASimulation.RushesNeeded && boosted.DevelopmentalStage.Juvenile())
			{
				DNASimulation.Mark(boosted);
			}
		}

		public override void CompTick()
		{
			if (!parent.IsHashIntervalTick(Interval) || steps == 0)
			{
				return;
			}
			Pawn? child = Occupant;
			if (child == null || child != boosted)
			{
				steps = 0;
				boosted = null;
				return;
			}
			Building_GrowthVat vat = Vat!;
			if (vat.Working && vat.PowerOn)
			{
				Boost(child, Bonus, Interval);
			}
		}

		private static void Boost(Pawn child, float bonus, int ticks)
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

		public override void PostExposeData()
		{
			Scribe_Values.Look(ref steps, "gmCumRushSteps", 0);
			Scribe_References.Look(ref boosted, "gmCumRushChild");
		}
	}

	/// <summary>The pod's cycle runs faster by the rush bonus: vanilla's CompTick takes this off the time left each tick.</summary>
	[HarmonyPatch(typeof(CompBiosculpterPod), nameof(CompBiosculpterPod.CycleSpeedFactor), MethodType.Getter)]
	internal static class Patch_CompBiosculpterPod_CycleSpeedFactor
	{
		private static void Postfix(CompBiosculpterPod __instance, ref float __result)
		{
			CompCumRush? rush = __instance.parent.GetComp<CompCumRush>();
			if (rush != null && rush.steps > 0)
			{
				__result *= 1f + rush.Bonus;
			}
		}
	}

	/// <summary>A rushed cycle glows milky white: vanilla colours the glow only here, from the cycle's operatingColor.</summary>
	[HarmonyPatch(typeof(CompBiosculpterPod), "ColorizeEffecter")]
	internal static class Patch_CompBiosculpterPod_ColorizeEffecter
	{
		private static void Prefix(CompBiosculpterPod __instance, ref Color color)
		{
			if (__instance.State == BiosculpterPodState.Occupied && __instance.parent.GetComp<CompCumRush>()?.Rushed == true)
			{
				color = CompCumRush.MilkWhite;
			}
		}
	}
}
