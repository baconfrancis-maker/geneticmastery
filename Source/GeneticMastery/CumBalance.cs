using System;
using System.Collections.Generic;
using System.Linq;
using Cumpilation.Common;
using Cumpilation.Cumflation;
using Cumpilation.Gathering;
using Cumpilation.Leaking;
using HarmonyLib;
using rjw;
using RimWorld;
using UnityEngine;
using Verse;

namespace GeneticMastery
{
	/// <summary>
	/// Cum balance: fixes for flaws in OTHER mods' cum collection that break this mod's cum economy.
	/// Every patch here targets another mod. Each one has its own Harmony category (applied one by one, so a
	/// broken target only disables that fix), a settings toggle, and a "remove when" note. The list, with the
	/// upstream code each one replaces, is in docs/TECHNICAL.md under "Cum balance".
	/// The onahole extension and rjw-genes fixes live in their integration assemblies (Source/GeneticMastery.Onahole,
	/// Source/GeneticMastery.RJWGenes) and plug into the sink hook below.
	/// </summary>
	public static class CumBalance
	{
		public const string CategoryBucketSplit = "GM.CumBalance.BucketSplit";
		public const string CategoryOverflow = "GM.CumBalance.Overflow";
		public const string CategoryMutualMasturbation = "GM.CumBalance.MutualMasturbation";
		public const string CategoryFilthCap = "GM.CumBalance.FilthCap";

		/// <summary>
		/// A container other than a Cumpilation bucket that can take fluid (the onahole bed's collector).
		/// Gets the pawn the fluid comes out of, the sex partner if any, the fluid and its amount in fluid units;
		/// returns the fluid units it did not take.
		/// </summary>
		public delegate float FluidSink(Pawn pawn, Pawn? partner, SexFluidDef fluid, float fluidAmount);

		/// <summary>Registered by integration assemblies, asked in order.</summary>
		public static readonly List<FluidSink> ExtraSinks = new List<FluidSink>();

		internal static GMSettings Settings => GeneticMasteryMod.Settings;

		/// <summary>Offers the fluid to the registered sinks; returns what none of them took.</summary>
		public static float TryExtraSinks(Pawn pawn, Pawn? partner, SexFluidDef fluid, float fluidAmount)
		{
			foreach (FluidSink sink in ExtraSinks)
			{
				if (fluidAmount <= 0f)
				{
					break;
				}
				try
				{
					fluidAmount = sink(pawn, partner, fluid, fluidAmount);
				}
				catch (Exception e)
				{
					Log.ErrorOnce($"[Genetic Mastery] cum balance: a fluid sink threw: {e}", 0x47_4D_43_42);
				}
			}
			return Math.Max(fluidAmount, 0f);
		}

		/// <summary>
		/// Cumpilation's buckets near the pawn, in its room, that take this fluid. Same rule as Cumpilation's
		/// GatheringUtility.FindGatherersInRangeInRoom (room cell within its check distance of the pawn, first
		/// building on it, pawn within that building's range), but it only scans the cells around the pawn out to
		/// the largest bucket range, instead of every cell of the room (outdoors: the whole outdoor map).
		/// </summary>
		public static List<Building> GatherersFor(Pawn pawn, SexFluidDef fluid)
		{
			var result = new List<Building>();
			Map map = pawn?.Map!;
			Room? room = pawn?.GetRoom();
			if (map == null || room == null || !pawn!.Spawned)
			{
				return result;
			}
			float radius = Math.Min(Cumpilation.Settings.MaxGatheringCheckDistance, MaxGathererRange);
			if (radius <= 0f)
			{
				return result;
			}
			IntVec3 at = pawn.PositionHeld;
			foreach (IntVec3 cell in GenRadial.RadialCellsAround(at, radius, true))
			{
				if (!cell.InBounds(map) || cell.GetRoom(map) != room)
				{
					continue;
				}
				Building building = cell.GetFirstBuilding(map);
				FluidGatheringBuilding? ext = building?.def.GetModExtension<FluidGatheringBuilding>();
				if (ext != null && building!.PositionHeld.InHorDistOf(at, ext.range)
					&& GatheringUtility.IsFluidSinkFor(building, fluid) && !result.Contains(building))
				{
					result.Add(building);
				}
			}
			return result;
		}

		private static float maxGathererRange = -1f;

		/// <summary>The largest catch range of any fluid gathering building, from the defs (cached).</summary>
		private static float MaxGathererRange
		{
			get
			{
				if (maxGathererRange < 0f)
				{
					maxGathererRange = 0f;
					foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
					{
						FluidGatheringBuilding? ext = def.GetModExtension<FluidGatheringBuilding>();
						if (ext != null)
						{
							maxGathererRange = Math.Max(maxGathererRange, ext.range);
						}
					}
				}
				return maxGathererRange;
			}
		}

		/// <summary>
		/// Turns <paramref name="fluidAmount"/> into items once, at Cumpilation's own rate (its FluidGatheringDef,
		/// else the fluid's consumable ratio), and shares them out over the buckets. Upstream made items per bucket
		/// instead, so every extra bucket added cum.
		/// <paramref name="randomRound"/>: round at random (fair on average, for many small amounts such as the
		/// overflow); otherwise round like upstream (up when the def says roundUp), but only once per orgasm.
		/// Returns the fluid that no bucket had room for (DeviceCap).
		/// </summary>
		public static float SpawnInGatherers(SexFluidDef fluid, float fluidAmount, IList<Building> gatherers, bool randomRound)
		{
			if (fluid == null || fluidAmount <= 0f || gatherers.Count == 0)
			{
				return fluidAmount;
			}
			FluidGatheringDef? gatheringDef = GatheringUtility.LookupFluidGatheringDef(fluid);
			ThingDef? thingDef;
			float units;
			if (gatheringDef != null && gatheringDef.thingDef != null && gatheringDef.fluidRequiredForOneUnit > 0f)
			{
				thingDef = gatheringDef.thingDef;
				units = fluidAmount / gatheringDef.fluidRequiredForOneUnit;
			}
			else if (fluid.consumable != null && fluid.consumableFluidRatio > 0f)
			{
				thingDef = fluid.consumable;
				units = fluidAmount * fluid.consumableFluidRatio;
			}
			else
			{
				return fluidAmount;
			}

			int count;
			if (randomRound)
			{
				count = GenMath.RoundRandom(units);
			}
			else if (gatheringDef?.roundUp == true)
			{
				count = (int)Math.Ceiling(units - 0.0001f);
			}
			else
			{
				count = (int)Math.Round(units, MidpointRounding.AwayFromZero);
			}
			if (gatheringDef != null && !gatheringDef.canProduceMoreThanOne)
			{
				count = Math.Min(count, 1);
			}
			if (count <= 0)
			{
				return 0f;
			}

			int[] shares = DeviceCap.Share(count, gatherers.Select(g => Mathf.FloorToInt(DeviceCap.RoomIn(g))).ToArray(),
				Rand.Range(0, gatherers.Count));
			int placed = 0;
			for (int i = 0; i < shares.Length; i++)
			{
				Place(thingDef, shares[i], gatherers[i]);
				DeviceCap.Caught(gatherers[i], shares[i]);
				placed += shares[i];
			}
			return placed >= count ? 0f : fluidAmount * (count - placed) / count;
		}

		private static void Place(ThingDef thingDef, int count, Building gatherer)
		{
			Map map = gatherer.Map;
			while (count > 0 && map != null)
			{
				Thing thing = ThingMaker.MakeThing(thingDef);
				thing.stackCount = Math.Min(count, Math.Max(1, thingDef.stackLimit));
				count -= thing.stackCount;
				// Direct like upstream (into the bucket's own cell); Near when that cell is full.
				if (!GenPlace.TryPlaceThing(thing, gatherer.PositionHeld, map, ThingPlaceMode.Direct))
				{
					GenPlace.TryPlaceThing(thing, gatherer.PositionHeld, map, ThingPlaceMode.Near);
				}
			}
		}

		/// <summary>Cumpilation's "cum flies around" test, plus mutual masturbation (fix 5) when enabled.</summary>
		public static bool FluidFliesAround(SexProps props)
		{
			return FluidUtility.IsSexWithFluidFlyingAround(props)
				|| (Settings.cbMutualMasturbation && props.sexType == xxx.rjwSextype.MutualMasturbation);
		}

		/// <summary>Applies each cum balance category on its own, so one broken target only loses that fix.</summary>
		internal static void PatchAll(Harmony harmony)
		{
			foreach (string category in new[] { CategoryBucketSplit, CategoryOverflow, CategoryMutualMasturbation, CumSpill.Category, CategoryFilthCap, FluidIncrease.Category })
			{
				TryPatchCategory(harmony, typeof(CumBalance).Assembly, category);
			}
			PawnFluid.cumpilationPatched = TryPatchCategory(harmony, typeof(CumBalance).Assembly, PawnFluid.Category);
		}

		/// <summary>Shared with the integration assemblies. False if the category could not be applied.</summary>
		public static bool TryPatchCategory(Harmony harmony, System.Reflection.Assembly assembly, string category)
		{
			try
			{
				harmony.PatchCategory(assembly, category);
				return true;
			}
			catch (Exception e)
			{
				// All or nothing: a category's patches work together (e.g. the spill ledger), so undo any half.
				try
				{
					harmony.UnpatchCategory(assembly, category);
				}
				catch (Exception)
				{
				}
				Log.Warning($"[Genetic Mastery] cum balance fix {category} could not be applied (the other mod changed?); "
					+ $"it stays off. {e.GetType().Name}: {e.Message}");
				return false;
			}
		}
	}

	/// <summary>
	/// The most cum one device (a cum bucket, an onahole bed's collector) catches from one ejaculation. What it can't
	/// take goes to the next device, and in the end to the floor. One ejaculation reaches a device by several routes and
	/// from several genitals, all in the same tick, so the tally is kept per device and tick.
	/// </summary>
	public static class DeviceCap
	{
		private static readonly Dictionary<Thing, float> caught = new Dictionary<Thing, float>();
		private static int tick = -1;

		/// <summary>Items this device may still catch right now.</summary>
		public static float RoomIn(Thing device)
		{
			int max = GeneticMasteryMod.Settings.maxCumPerDevice;
			if (max <= 0)
			{
				return int.MaxValue / 2;
			}
			int now = Find.TickManager.TicksGame;
			if (now != tick)
			{
				tick = now;
				caught.Clear();
			}
			return Math.Max(0f, max - caught.GetValueOrDefault(device));
		}

		/// <summary>Counts items the device caught. Call after RoomIn.</summary>
		public static void Caught(Thing device, float items)
		{
			if (items > 0f && GeneticMasteryMod.Settings.maxCumPerDevice > 0)
			{
				caught[device] = caught.GetValueOrDefault(device) + items;
			}
		}

		/// <summary>
		/// Shares count evenly over devices with this much room each. The remainder goes round from the device at
		/// start, so none is favoured. The shares add up to less than count when there isn't room for all.
		/// </summary>
		public static int[] Share(int count, int[] room, int start)
		{
			int n = room.Length;
			var shares = new int[n];
			while (count > 0)
			{
				List<int> open = Enumerable.Range(0, n).Select(i => (start + i) % n).Where(i => shares[i] < room[i]).ToList();
				if (open.Count == 0)
				{
					break;
				}
				int each = count / open.Count, extra = count % open.Count;
				for (int k = 0; k < open.Count; k++)
				{
					int give = Math.Min(each + (k < extra ? 1 : 0), room[open[k]] - shares[open[k]]);
					shares[open[k]] += give;
					count -= give;
				}
			}
			return shares;
		}
	}

	/// <summary>
	/// FIX 1, PATCH ON CUMPILATION (GatheringUtility.FillFluidGatherers): one orgasm's cum is made once and shared
	/// out over the buckets in range. Upstream gives every bucket the full amount (its own TODO: "Right now we
	/// multiply"), its split formula is amount / (n - 1) + 1, and it rounds up per bucket, so each bucket adds at
	/// least one cum. Everything else is upstream's: same trigger, same buckets, same rate.
	/// With no bucket for the fluid, or more than they may catch (DeviceCap), the cum goes to a registered sink (the
	/// onahole bed's collector, fix 3). RJW puts its own filth on the floor for every orgasm, so the rest needs none here.
	/// Remove when Cumpilation makes items once per orgasm.
	/// </summary>
	[HarmonyPatchCategory(CumBalance.CategoryBucketSplit)]
	[HarmonyPatch(typeof(GatheringUtility), nameof(GatheringUtility.FillFluidGatherers))]
	internal static class Patch_GatheringUtility_FillFluidGatherers
	{
		private static bool Prefix(SexProps props)
		{
			if (!CumBalance.Settings.cbBucketSplit)
			{
				return true;
			}
			Pawn pawn = props?.pawn!;
			if (pawn == null || pawn.Map == null || !pawn.Spawned || !CumBalance.FluidFliesAround(props!))
			{
				return false;
			}
			foreach (ISexPartHediff genital in FluidUtility.GetGenitalsWithFluids(pawn, true))
			{
				HediffComp_SexPart comp = genital.GetPartComp();
				SexFluidDef fluid = comp.Fluid;
				float amount = comp.FluidAmount;
				if (fluid == null || amount <= 0f)
				{
					continue;
				}
				List<Building> gatherers = CumBalance.GatherersFor(pawn, fluid);
				amount = CumBalance.SpawnInGatherers(fluid, amount, gatherers, randomRound: false);
				if (amount > 0f && CumBalance.Settings.cbOnaholeBed)
				{
					CumBalance.TryExtraSinks(pawn, props!.partner, fluid, amount);
				}
			}
			return false;
		}
	}

	/// <summary>
	/// FIX 2, PATCH ON CUMPILATION (JobDriver_OverflowingCumflation.SpawnFilth, private): a pawn over 1.0 cumflation
	/// sprays the excess out. Upstream drops one floor filth per 0.075 severity, about 1/15 of what leaking the same
	/// severity gives, and nothing catches it. Here the spray is worth what leaking it would be (Cumpilation's
	/// HediffComp_LeakCum rate, with its leak multiplier setting) and goes into the pawn's onahole bed collector,
	/// else into buckets in range. With neither, or what they could not take, upstream sprays as before.
	/// Remove when Cumpilation collects overflow.
	/// </summary>
	[HarmonyPatchCategory(CumBalance.CategoryOverflow)]
	[HarmonyPatch(typeof(JobDriver_OverflowingCumflation), "SpawnFilth")]
	internal static class Patch_JobDriver_OverflowingCumflation_SpawnFilth
	{
		/// <summary>Severity upstream removes per spray (hard-coded in its toil, next to the SpawnFilth call).</summary>
		private const float SeverityPerSpray = 0.075f;

		private static bool Prefix(JobDriver_OverflowingCumflation __instance)
		{
			if (!CumBalance.Settings.cbOverflowCapture)
			{
				return true;
			}
			Pawn pawn = __instance.pawn;
			if (pawn?.Map == null)
			{
				return true;
			}
			Hediff hediff = CumflationUtility.GetOrCreateCumflationHediff(pawn);
			List<FluidSource>? sources = hediff.TryGetComp<HediffComp_SourceStorage>()?.sources;
			SexFluidDef? fluid = sources != null && sources.TryRandomElementByWeight(s => s.amount, out FluidSource source)
				? source.fluid
				: Cumpilation.DefOfs.Cum;
			if (fluid == null)
			{
				return true;
			}

			float leakMult = hediff.def.CompProps<HediffCompProperties_LeakCum>()?.leakMult ?? 1f;
			float fluidAmount = CumflationUtility.FluidAmountRequiredToCumflatePawn(pawn, fluid) * SeverityPerSpray
				* leakMult * Cumpilation.Leaking.Settings.LeakMult;
			if (fluidAmount <= 0f)
			{
				return true;
			}

			float left = CumBalance.TryExtraSinks(pawn, null, fluid, fluidAmount);
			if (left > 0f)
			{
				left = CumBalance.SpawnInGatherers(fluid, left, CumBalance.GatherersFor(pawn, fluid), randomRound: true);
			}
			// Anything not caught is sprayed by upstream, as before.
			return left > 0.01f;
		}
	}

	/// <summary>
	/// FIX 5, PATCH ON CUMPILATION (FluidUtility.IsSexWithFluidFlyingAround): mutual masturbation counts as cum
	/// flying around, like handjobs and solo masturbation, so buckets catch it (and bukkake applies). Upstream's
	/// list leaves it out, so that cum went nowhere.
	/// Remove when Cumpilation adds it.
	/// </summary>
	[HarmonyPatchCategory(CumBalance.CategoryMutualMasturbation)]
	[HarmonyPatch(typeof(FluidUtility), nameof(FluidUtility.IsSexWithFluidFlyingAround))]
	internal static class Patch_FluidUtility_IsSexWithFluidFlyingAround
	{
		private static void Postfix(SexProps props, ref bool __result)
		{
			if (!__result && CumBalance.Settings.cbMutualMasturbation && props?.sexType == xxx.rjwSextype.MutualMasturbation)
			{
				__result = true;
			}
		}
	}

	/// <summary>
	/// FIX 7, PATCH ON VANILLA (FilthMaker.TryMakeFilth, the private overload every public one ends in): a cap on
	/// cum filth per map. RJW (every orgasm), Cumpilation (leaking, overflow) and our spill all make floor filth and
	/// nothing limits the total; lots of it slows cleaning and Cumpilation's advanced buckets, which go through
	/// every thing in their room every 250 ticks. At the cap, new cum filth just doesn't appear; filth already on a cell still thickens.
	/// Only filth of a sex fluid (SexFluidDef.filth, FluidGatheringDef.filth); other filth is untouched.
	/// </summary>
	[HarmonyPatchCategory(CumBalance.CategoryFilthCap)]
	[HarmonyPatch]
	internal static class Patch_FilthMaker_TryMakeFilth_CumCap
	{
		private static HashSet<ThingDef>? cumFilth;

		private static System.Reflection.MethodBase TargetMethod()
			=> AccessTools.Method(typeof(FilthMaker), "TryMakeFilth", new[]
			{
				typeof(IntVec3), typeof(Map), typeof(ThingDef), typeof(IEnumerable<string>), typeof(bool),
				typeof(Filth).MakeByRefType(), typeof(FilthSourceFlags),
			});

		private static HashSet<ThingDef> CumFilth
		{
			get
			{
				if (cumFilth == null)
				{
					cumFilth = new HashSet<ThingDef>();
					foreach (SexFluidDef fluid in DefDatabase<SexFluidDef>.AllDefs)
					{
						if (fluid.filth != null)
						{
							cumFilth.Add(fluid.filth);
						}
					}
					foreach (FluidGatheringDef gathering in DefDatabase<FluidGatheringDef>.AllDefs)
					{
						if (gathering.filth != null)
						{
							cumFilth.Add(gathering.filth);
						}
					}
				}
				return cumFilth;
			}
		}

		private static bool Prefix(IntVec3 c, Map map, ThingDef filthDef, ref bool __result)
		{
			GMSettings s = CumBalance.Settings;
			if (!s.cbFilthCap || map == null || filthDef == null || !CumFilth.Contains(filthDef) || !c.InBounds(map))
			{
				return true;
			}
			// Thickening filth already on the cell adds no new thing: always allowed.
			if (c.GetFirstThing(map, filthDef) != null)
			{
				return true;
			}
			int count = 0;
			foreach (ThingDef def in CumFilth)
			{
				count += map.listerThings.ThingsOfDef(def).Count;
			}
			if (count < s.maxCumFilth)
			{
				return true;
			}
			__result = false;
			return false;
		}
	}
}
