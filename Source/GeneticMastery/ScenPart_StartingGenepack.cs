using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace GeneticMastery
{
	/// <summary>Scenario part: the player starts with a genepack holding one chosen gene. (Vanilla's part makes a random one.)</summary>
	public class ScenPart_StartingGenepack : ScenPart
	{
		public GeneDef? gene;

		public override void ExposeData()
		{
			base.ExposeData();
			Scribe_Defs.Look(ref gene, "gene");
		}

		public override bool HasNullDefs() => base.HasNullDefs() || gene == null;

		public override int GetHashCode() => base.GetHashCode() ^ (gene?.GetHashCode() ?? 0);

		private static IEnumerable<GeneDef> PossibleGenes => DefDatabase<GeneDef>.AllDefs.Where(g => g.biostatArc == 0);

		public override void Randomize() => gene = PossibleGenes.RandomElement();

		public override void DoEditInterface(Listing_ScenEdit listing)
		{
			Rect rect = listing.GetScenPartRect(this, RowHeight);
			if (Widgets.ButtonText(rect, gene?.LabelCap ?? "None".Translate()))
			{
				Find.WindowStack.Add(new FloatMenu(PossibleGenes.OrderBy(g => g.label)
					.Select(g => new FloatMenuOption(g.LabelCap, () => gene = g)).ToList()));
			}
		}

		public override string Summary(Scenario scen) =>
			ScenSummaryList.SummaryWithList(scen, ScenPart_StartingThing_Defined.PlayerStartWithTag, ScenPart_StartingThing_Defined.PlayerStartWithIntro);

		public override IEnumerable<string> GetSummaryListEntries(string tag)
		{
			if (tag == ScenPart_StartingThing_Defined.PlayerStartWithTag && gene != null)
			{
				yield return ThingDefOf.Genepack.LabelCap + " (" + gene.label + ")";
			}
		}

		public override IEnumerable<Thing> PlayerStartingThings()
		{
			if (gene != null)
			{
				var pack = (Genepack)ThingMaker.MakeThing(ThingDefOf.Genepack);
				pack.Initialize(new List<GeneDef> { gene });
				yield return pack;
			}
		}
	}
}
