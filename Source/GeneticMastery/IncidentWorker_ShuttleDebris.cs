using System.Collections.Generic;
using RimWorld;
using Verse;

namespace GeneticMastery
{
	/// <summary>
	/// The Mad Scientist start's shuttle comes down in pieces: drops <see cref="Pieces"/> pieces of GM_ShuttleWreckage near
	/// the colonist, close together, with a letter. Vanilla's IncidentWorker_ShipChunkDrop with our building, a fixed
	/// number and the smaller explosion. Only the scenario starts it (baseChance 0).
	/// </summary>
	public class IncidentWorker_ShuttleDebris : IncidentWorker
	{
		private const int Pieces = 3;
		private const int MaxDistanceFromColonist = 40;

		protected override bool CanFireNowSub(IncidentParms parms) =>
			base.CanFireNowSub(parms) && parms.target is Map map && TryFindFirstCell(map, out _);

		protected override bool TryExecuteWorker(IncidentParms parms)
		{
			var map = (Map)parms.target;
			if (!TryFindFirstCell(map, out IntVec3 first))
			{
				return false;
			}
			var dropped = new List<TargetInfo>();
			Drop(first);
			while (dropped.Count < Pieces && (TryFindCell(map, first, 6, true, out IntVec3 cell)
				|| TryFindCell(map, first, 20, true, out cell) || TryFindFirstCell(map, out cell)))
			{
				Drop(cell);
			}
			SendStandardLetter(parms, new LookTargets(dropped));
			return true;

			void Drop(IntVec3 cell)
			{
				SkyfallerMaker.SpawnSkyfaller(GMDefOf.ShipChunkIncoming_SmallExplosion, GMDefOf.GM_ShuttleWreckage, cell, map);
				dropped.Add(new TargetInfo(cell, map));
			}
		}

		/// <summary>Near a colonist and within walking reach, or else anywhere on the map.</summary>
		private static bool TryFindFirstCell(Map map, out IntVec3 cell)
		{
			IntVec3 center = map.mapPawns.FreeColonistsSpawned.Count > 0 ? map.mapPawns.FreeColonistsSpawned[0].Position : map.Center;
			return TryFindCell(map, center, MaxDistanceFromColonist, true, out cell) || TryFindCell(map, map.Center, 999999, false, out cell);
		}

		// Vanilla's check keeps falling pieces off colonists, buildings, items and each other.
		private static bool TryFindCell(Map map, IntVec3 near, int maxDistance, bool reachable, out IntVec3 cell) =>
			CellFinderLoose.TryFindSkyfallerCell(GMDefOf.ShipChunkIncoming_SmallExplosion, map,
				GMDefOf.GM_ShuttleWreckage.terrainAffordanceNeeded ?? TerrainAffordanceDefOf.Light, out cell, 10, near, maxDistance,
				allowRoofedCells: false, colonyReachable: reachable);
	}
}
