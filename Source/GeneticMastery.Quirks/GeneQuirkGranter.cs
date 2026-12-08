using System.Collections.Generic;
using RJWQuirks;
using Verse;

namespace GeneticMastery.Quirks
{
	public static class GeneQuirkGranter
	{
		/// <summary>Grants every quirk that the pawn's active genes ask for. Safe to call repeatedly.</summary>
		public static void TryGrant(Pawn? pawn)
		{
			if (pawn?.genes == null)
			{
				return;
			}
			ThingComp_QuirkTracker? tracker = pawn.GetComp<ThingComp_QuirkTracker>();
			if (tracker == null)
			{
				return;
			}

			List<Gene> genes = pawn.genes.GenesListForReading;
			for (int i = 0; i < genes.Count; i++)
			{
				Gene gene = genes[i];
				GrantQuirksExtension? ext = gene.def.GetModExtension<GrantQuirksExtension>();
				if (ext == null || !gene.Active)
				{
					continue;
				}
				foreach (QuirkDef quirk in ext.quirks)
				{
					// TryAdd checks duplicates, conflicts and the quirk's requirements itself.
					if (tracker.TryAdd(quirk) && Prefs.DevMode)
					{
						Log.Message($"[Genetic Mastery] {pawn.LabelShort} gained quirk {quirk.defName} from gene {gene.def.defName}");
					}
				}
			}
		}
	}
}
