using System.Collections.Generic;
using Cumpilation.Gathering;
using RimWorld;
using UnityEngine;
using Verse;

namespace GeneticMastery
{
	/// <summary>
	/// Shows where Cumpilation's cum buckets work, which the game never says: the catch range (sex within
	/// <see cref="FluidGatheringBuilding.range"/> cells, same room; flying cum and spill) and, for buckets that
	/// clean, the cleaning range (<see cref="PassiveFluidGathererCompProperties.range"/>). Added to the buckets by
	/// 1.7/Patches/Cumpilation_GM_CatchRange.xml, which also removes the advanced bucket's plain white
	/// specialDisplayRadius ring, drawn here in its own colour instead.
	/// </summary>
	public static class CatchRange
	{
		public static readonly Color CatchColor = new Color(0.56f, 0.83f, 0.88f); // the mod's #8fd3e0
		public static readonly Color CleanColor = new Color(0.95f, 0.80f, 0.40f);

		public static float CatchRadius(ThingDef def) => def.GetModExtension<FluidGatheringBuilding>()?.range ?? 0f;

		public static float CleanRadius(ThingDef def) => def.GetCompProperties<PassiveFluidGathererCompProperties>()?.range ?? 0f;
	}

	public class CompProperties_GMCatchRange : CompProperties
	{
		public CompProperties_GMCatchRange()
		{
			compClass = typeof(CompGMCatchRange);
		}
	}

	public class CompGMCatchRange : ThingComp
	{
		private readonly List<IntVec3> catchCells = new List<IntVec3>();
		private readonly List<IntVec3> cleanCells = new List<IntVec3>();
		private int cachedAt = -99999;

		public override void PostDrawExtraSelectionOverlays()
		{
			base.PostDrawExtraSelectionOverlays();
			if (!parent.Spawned)
			{
				return;
			}
			// Rooms change rarely; refresh about once a second of game time (or on unpause after a long pause).
			int now = Find.TickManager.TicksGame;
			if (now - cachedAt > 60 || now < cachedAt)
			{
				cachedAt = now;
				FillRoomCells(catchCells, CatchRange.CatchRadius(parent.def));
				FillRoomCells(cleanCells, CatchRange.CleanRadius(parent.def));
			}
			if (cleanCells.Count > 0)
			{
				GenDraw.DrawFieldEdges(cleanCells, CatchRange.CleanColor, null);
			}
			if (catchCells.Count > 0)
			{
				GenDraw.DrawFieldEdges(catchCells, CatchRange.CatchColor, null);
			}
		}

		/// <summary>Cells within the radius that are in the bucket's room: the cells a pawn can be in to count.</summary>
		private void FillRoomCells(List<IntVec3> cells, float radius)
		{
			cells.Clear();
			Map map = parent.Map;
			Room? room = parent.GetRoom();
			if (radius <= 0f || map == null || room == null)
			{
				return;
			}
			foreach (IntVec3 cell in GenRadial.RadialCellsAround(parent.Position, radius, true))
			{
				if (cell.InBounds(map) && cell.GetRoom(map) == room)
				{
					cells.Add(cell);
				}
			}
		}

		public override string? CompInspectStringExtra()
		{
			string text = "GM_CatchRangeInspect".Translate(CatchRange.CatchRadius(parent.def));
			float clean = CatchRange.CleanRadius(parent.def);
			if (clean > 0f)
			{
				text += "\n" + "GM_CleanRangeInspect".Translate(clean);
			}
			return text;
		}
	}

	/// <summary>The same ranges as plain circles while placing (the room is not known yet).</summary>
	public class PlaceWorker_GMCatchRange : PlaceWorker
	{
		public override void DrawGhost(ThingDef def, IntVec3 center, Rot4 rot, Color ghostCol, Thing? thing = null)
		{
			float clean = CatchRange.CleanRadius(def);
			if (clean > 0f)
			{
				GenDraw.DrawRadiusRing(center, clean, CatchRange.CleanColor, null);
			}
			float catchRadius = CatchRange.CatchRadius(def);
			if (catchRadius > 0f)
			{
				GenDraw.DrawRadiusRing(center, catchRadius, CatchRange.CatchColor, null);
			}
		}
	}

	/// <summary>Adds the ranges to the description of every building that gathers fluid (Cumpilation's buckets).</summary>
	[StaticConstructorOnStartup]
	internal static class CatchRangeDescriptions
	{
		static CatchRangeDescriptions()
		{
			foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
			{
				float catchRadius = CatchRange.CatchRadius(def);
				if (catchRadius <= 0f)
				{
					continue;
				}
				string extra = "GM_CatchRangeDesc".Translate(catchRadius);
				float clean = CatchRange.CleanRadius(def);
				if (clean > 0f)
				{
					extra += " " + "GM_CleanRangeDesc".Translate(clean);
				}
				def.description = (def.description ?? "") + "\n\n" + extra;
			}
		}
	}
}
