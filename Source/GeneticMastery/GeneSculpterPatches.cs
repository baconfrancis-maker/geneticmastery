using System.Linq;
using Cumpilation.Fluids;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace GeneticMastery
{
	// Vanilla's biosculpter pod methods are not virtual. Every patch here acts on the gene sculpter only
	// (CompGeneSculpterPod); vanilla pods and growth vats are untouched. The one exception is OldPods, for old saves.

	/// <summary>Never says "nutrition not loaded": that state means the growth side is in use.</summary>
	[HarmonyPatch(typeof(CompBiosculpterPod), nameof(CompBiosculpterPod.CannotUseNowReason))]
	internal static class Patch_CannotUseNowReason
	{
		private static void Postfix(CompBiosculpterPod __instance, ref string? __result)
		{
			if (__instance is CompGeneSculpterPod pod && pod.PowerOn && pod.Sculpter.GrowthBusy)
			{
				__result = "GM_GrowthBusy".Translate();
			}
		}
	}

	[HarmonyPatch(typeof(CompBiosculpterPod), nameof(CompBiosculpterPod.CanAcceptOnceCycleChosen))]
	internal static class Patch_CanAcceptOnceCycleChosen
	{
		private static void Postfix(CompBiosculpterPod __instance, ref bool __result)
		{
			if (__result && __instance is CompGeneSculpterPod pod && pod.Sculpter.GrowthBusy)
			{
				__result = false;
			}
		}
	}

	/// <summary>Our cycles' own rules, and the DNA cost of every cycle.</summary>
	[HarmonyPatch(typeof(CompBiosculpterPod), nameof(CompBiosculpterPod.CannotUseNowPawnCycleReason),
		new[] { typeof(Pawn), typeof(Pawn), typeof(CompBiosculpterPod_Cycle), typeof(bool) })]
	internal static class Patch_CannotUseNowPawnCycleReason
	{
		private static void Postfix(CompBiosculpterPod __instance, Pawn hauler, Pawn biosculptee, CompBiosculpterPod_Cycle cycle,
			ref string? __result)
		{
			if (__result == null && biosculptee != null && __instance is CompGeneSculpterPod pod)
			{
				__result = (cycle as CompBiosculpterPod_GeneCycle)?.CannotUseReason(hauler ?? biosculptee, biosculptee)
					?? (cycle is Comp_BiosculpterPod_FluidIncreaseCycle && FluidIncrease.AtLimit(biosculptee)
						? (string)"GM_FluidIncreaseMaxed".Translate(FluidIncrease.PenisLimit.ToString("0")) : null)
					?? pod.Tank.StartReason(pod.DnaCostFor(cycle, biosculptee));
			}
		}
	}

	/// <summary>The DNA cost is fixed when the pawn enters (priced before, owed only on success) and drained over the cycle.</summary>
	[HarmonyPatch(typeof(CompBiosculpterPod), nameof(CompBiosculpterPod.TryAcceptPawn),
		new[] { typeof(Pawn), typeof(CompBiosculpterPod_Cycle) })]
	internal static class Patch_TryAcceptPawn
	{
		private static void Prefix(CompBiosculpterPod __instance, Pawn pawn, CompBiosculpterPod_Cycle cycle, out int __state)
		{
			__state = __instance is CompGeneSculpterPod pod && pawn != null ? pod.DnaCostFor(cycle, pawn) : 0;
		}

		private static void Postfix(CompBiosculpterPod __instance, bool __result, int __state)
		{
			if (__result && __instance is CompGeneSculpterPod pod)
			{
				pod.BeginDrain(__state);
			}
		}
	}

	/// <summary>Vanilla empties the nutrition here; ours is ready again at once.</summary>
	[HarmonyPatch(typeof(CompBiosculpterPod), nameof(CompBiosculpterPod.EjectContents))]
	internal static class Patch_EjectContents
	{
		private static void Postfix(CompBiosculpterPod __instance)
		{
			if (__instance is CompGeneSculpterPod pod)
			{
				pod.BeginDrain(0);
				pod.UpdateReadiness();
			}
		}
	}

	/// <summary>The gene sculpter doesn't bind to a pawn.</summary>
	[HarmonyPatch(typeof(CompBiosculpterPod), nameof(CompBiosculpterPod.SetBiotuned))]
	internal static class Patch_SetBiotuned
	{
		private static bool Prefix(CompBiosculpterPod __instance) => __instance is not CompGeneSculpterPod;
	}

	/// <summary>DNA rush: vanilla's CompTick takes this off the time left each tick.</summary>
	[HarmonyPatch(typeof(CompBiosculpterPod), nameof(CompBiosculpterPod.CycleSpeedFactor), MethodType.Getter)]
	internal static class Patch_CycleSpeedFactor
	{
		private static void Postfix(CompBiosculpterPod __instance, ref float __result)
		{
			if (__instance is CompGeneSculpterPod && __instance.parent.GetComp<CompDnaRush>() is { steps: > 0 } rush)
			{
				__result *= 1f + rush.Bonus;
			}
		}
	}

	/// <summary>
	/// The gene sculpter's lights are white whatever the cycle's own colour, also when it stands ready (vanilla: green);
	/// milky for adults in a cycle, red for a DNA extraction.
	/// </summary>
	[HarmonyPatch(typeof(CompBiosculpterPod), "ColorizeEffecter")]
	internal static class Patch_ColorizeEffecter
	{
		private static void Prefix(CompBiosculpterPod __instance, ref Color color)
		{
			if (__instance is CompGeneSculpterPod)
			{
				color = __instance.Occupant?.ageTracker.Adult != true ? Color.white
					: __instance.CurrentCycle is CompBiosculpterPod_ExtractDnaCycle ? GeneSculpting.ExtractionRed
					: GeneSculpting.MilkWhite;
			}
		}
	}

	/// <summary>
	/// Haulers fill the cum tank right up to its target. Vanilla only calls them below autoRefuelPercent (80%) of it, which
	/// we keep while the machine is draining the tank: otherwise someone would bring cum one piece at a time.
	/// </summary>
	[HarmonyPatch(typeof(CompRefuelable), nameof(CompRefuelable.ShouldAutoRefuelNow), MethodType.Getter)]
	internal static class Patch_ShouldAutoRefuelNow
	{
		private static void Postfix(CompRefuelable __instance, ref bool __result)
		{
			if (!__result && __instance is CompDnaTank { IsFull: false, TargetFuelLevel: > 0f }
				&& __instance.parent is Building_GeneSculpter { Draining: false })
			{
				__result = __instance.ShouldAutoRefuelNowIgnoringFuelPct;
			}
		}
	}

	/// <summary>
	/// Counting who is still on a map, vanilla looks into one holder per building and prefers the pod comp, so it would
	/// miss a child on the growth side.
	/// </summary>
	[HarmonyPatch(typeof(MapPawns), "PlayerEjectablePodHolder")]
	internal static class Patch_MapPawns_PlayerEjectablePodHolder
	{
		private static void Postfix(Thing thing, ref IThingHolder __result)
		{
			if (thing is Building_GeneSculpter { GrowthBusy: true } sculpter)
			{
				__result = sculpter;
			}
		}
	}

	/// <summary>An embryo's "insert into growth vat" button also finds gene sculpters when no growth vat is free.</summary>
	[HarmonyPatch(typeof(HumanEmbryo), "BestAvailableGrowthVat")]
	internal static class Patch_HumanEmbryo_BestAvailableGrowthVat
	{
		private static void Postfix(HumanEmbryo __instance, ref Building_GrowthVat? __result)
		{
			if (__result == null && __instance.MapHeld is { } map)
			{
				__result = map.listerBuildings.AllBuildingsColonistOfDef(GMDefOf.GM_GeneSculpter).OfType<Building_GeneSculpter>()
					.Where(s => !s.GrowthBusy && s.PowerOn && s.Pod.State != BiosculpterPodState.Occupied && s.Pod.queuedEnterJob == null)
					.OrderBy(s => s.Position.DistanceToSquared(__instance.PositionHeld))
					.FirstOrDefault();
			}
		}
	}

	/// <summary>
	/// Saves from before the gene sculpter: our gene cycles ran in vanilla pods. Those cycles are gone, and a pod without
	/// its cycle throws every tick, so let the occupant out and forget the planned one.
	/// </summary>
	[HarmonyPatch(typeof(CompBiosculpterPod), nameof(CompBiosculpterPod.PostSpawnSetup))]
	internal static class Patch_OldPods
	{
		private static readonly AccessTools.FieldRef<CompBiosculpterPod, string?> CycleKey =
			AccessTools.FieldRefAccess<CompBiosculpterPod, string?>("currentCycleKey");

		private static void Postfix(CompBiosculpterPod __instance, bool respawningAfterLoad)
		{
			if (!respawningAfterLoad || __instance is CompGeneSculpterPod)
			{
				return;
			}
			if (__instance.queuedEnterJob?.biosculpterCycleKey?.StartsWith("gm_") == true)
			{
				__instance.ClearQueuedInformation();
			}
			if (CycleKey(__instance)?.StartsWith("gm_") == true)
			{
				LongEventHandler.ExecuteWhenFinished(() =>
				{
					if (__instance.parent.Spawned)
					{
						__instance.EjectContents(false, false);
					}
				});
			}
		}
	}
}
