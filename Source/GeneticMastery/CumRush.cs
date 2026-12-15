using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace GeneticMastery
{
	/// <summary>The biosculpter pod's cum tank: the refuelable comp that takes cum (another mod could add other fuel).</summary>
	public static class CumTank
	{
		public static CompRefuelable? Of(ThingWithComps pod)
		{
			foreach (CompRefuelable comp in pod.GetComps<CompRefuelable>())
			{
				if (comp.Props.fuelFilter.Allows(GMDefOf.Cumpilation_Cum))
				{
					return comp;
				}
			}
			return null;
		}

		/// <summary>Why the tank can't pay this cost, or null.</summary>
		public static string? TooLowReason(ThingWithComps pod, int cost)
		{
			float have = Of(pod)?.Fuel ?? 0f;
			return have + 0.01f < cost ? "GM_TankTooLow".Translate(cost, Mathf.FloorToInt(have)) : null;
		}

		public static void Pay(ThingWithComps pod, int cost)
		{
			CompRefuelable? tank = Of(pod);
			if (tank != null && cost > 0)
			{
				tank.ConsumeFuel(Mathf.Min(cost, tank.Fuel));
			}
		}
	}

	/// <summary>
	/// Cum rush (docs/DESIGN.md section 3): while any cycle runs in the pod, vanilla or ours, pay cum from the cum tank
	/// to skip cycle time. Only offered when the colony's primary ideoligion has the Genetic Mastery meme (or the
	/// meme requirement is turned off in the settings).
	/// </summary>
	public class CompCumRush : ThingComp
	{
		/// <summary>Vanilla's private "cycle time left" (in cycle ticks, before the pod's speed factors).</summary>
		private static readonly AccessTools.FieldRef<CompBiosculpterPod, float> TicksRemaining =
			AccessTools.FieldRefAccess<CompBiosculpterPod, float>("currentCycleTicksRemaining");

		private static int CumPerHour => GeneticMasteryMod.Settings.rushCumPerHour;

		private CompBiosculpterPod? Pod => parent.GetComp<CompBiosculpterPod>();

		private static bool ColonyFollowsMeme()
		{
			if (!GeneticMasteryMod.Settings.requireMeme)
			{
				return true;
			}
			Ideo? ideo = Faction.OfPlayer?.ideos?.PrimaryIdeo;
			return ideo != null && ideo.HasMeme(GMDefOf.GM_GeneticMastery);
		}

		/// <summary>Cum to skip this many cycle ticks: the per-hour price, pro rata, rounded up.</summary>
		private static int Cost(float ticks) =>
			Mathf.CeilToInt(ticks / GenDate.TicksPerHour * CumPerHour - 0.001f);

		/// <summary>Skips up to <paramref name="ticks"/> of the running cycle and pays for them from the tank.</summary>
		private void Rush(float ticks)
		{
			CompBiosculpterPod? pod = Pod;
			if (pod == null || pod.State != BiosculpterPodState.Occupied)
			{
				return;
			}
			ticks = Mathf.Min(ticks, TicksRemaining(pod));
			int cost = Cost(ticks);
			if (ticks <= 0f || CumTank.TooLowReason(parent, cost) != null)
			{
				return;
			}
			CumTank.Pay(parent, cost);
			// At 0 the pod finishes the cycle on its next tick.
			TicksRemaining(pod) = Mathf.Max(0f, TicksRemaining(pod) - ticks);
		}

		private Command_Action RushCommand(string key, float ticks)
		{
			int cost = Cost(ticks);
			var command = new Command_Action
			{
				defaultLabel = (key + "Label").Translate(),
				defaultDesc = (key + "Desc").Translate(cost, Mathf.FloorToInt(CumTank.Of(parent)?.Fuel ?? 0f)),
				icon = GMDefOf.Cumpilation_Cum.uiIcon,
				action = () => Rush(ticks),
			};
			string? reason = CumTank.TooLowReason(parent, cost);
			if (reason != null)
			{
				command.Disable(reason);
			}
			return command;
		}

		public override IEnumerable<Gizmo> CompGetGizmosExtra()
		{
			CompBiosculpterPod? pod = Pod;
			if (pod == null || parent.Faction != Faction.OfPlayer || pod.State != BiosculpterPodState.Occupied
				|| CumTank.Of(parent) == null || !ColonyFollowsMeme())
			{
				yield break;
			}
			float remaining = TicksRemaining(pod);
			if (remaining <= 0f)
			{
				yield break;
			}
			if (remaining > GenDate.TicksPerHour)
			{
				yield return RushCommand("GM_RushHour", GenDate.TicksPerHour);
			}
			yield return RushCommand("GM_RushAll", remaining);
		}
	}
}
