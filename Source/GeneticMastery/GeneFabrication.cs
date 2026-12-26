using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace GeneticMastery
{
	/// <summary>Cost rules for fabricating a gene. See docs/DESIGN.md section 2.</summary>
	public static class GeneFabrication
	{
		private static GMSettings S => GeneticMasteryMod.Settings;

		/// <summary>
		/// (complexity + |metabolism|) x 100 cum, at least 100 (for genes with no other cost); archite genes x2.
		/// The numbers are mod settings; these are the defaults.
		/// </summary>
		public static int CumCost(GeneDef gene)
		{
			int cost = Math.Max(S.minCumCost, (gene.biostatCpx + Math.Abs(gene.biostatMet)) * S.cumPerPoint);
			return IsArchite(gene) ? (int)Math.Round(cost * S.architeMultiplier) : cost;
		}

		/// <summary>Removing a gene in the gene sculpter, in DNA: the fabrication cost x the removal setting (default 100%).</summary>
		public static int RemovalCost(GeneDef gene) => (int)Math.Round(CumCost(gene) * S.removalCostFactor);

		public static int ArchiteCost(GeneDef gene) => Math.Max(0, gene.biostatArc);

		public static bool IsArchite(GeneDef gene) => gene.biostatArc > 0;

		public static string CostText(GeneDef gene)
		{
			string cost = "GM_FabricationCost".Translate(CumCost(gene));
			if (IsArchite(gene))
			{
				cost += ", " + "GM_FabricationArchiteCost".Translate(ArchiteCost(gene));
			}
			return cost;
		}

		/// <summary>Every gene the given recipe can make.</summary>
		public static IEnumerable<GeneDef> GenesFor(RecipeDef recipe)
		{
			bool archite = recipe.GetModExtension<GeneFabricationRecipeExtension>()?.archite ?? false;
			return DefDatabase<GeneDef>.AllDefsListForReading.Where(g => IsArchite(g) == archite);
		}
	}

	/// <summary>Marks a recipe as gene fabrication; archite recipes list (and charge for) archite genes only.</summary>
	public class GeneFabricationRecipeExtension : DefModExtension
	{
		public bool archite;
	}

	/// <summary>A production bill that remembers which gene to fabricate.</summary>
	public class Bill_FabricateGene : Bill_Production
	{
		public GeneDef? gene;

		public Bill_FabricateGene() { }

		public Bill_FabricateGene(RecipeDef recipe, Precept_ThingStyle? precept = null) : base(recipe, precept) { }

		// (Bill_Production.BaseLabel is sealed, so override the public labels instead.)
		public override string Label => gene == null
			? $"{recipe.label} ({"GM_ChooseGene".Translate()})"
			: $"{recipe.label}: {gene.label}";

		public override string LabelCap => Label.CapitalizeFirst();

		// No gene chosen yet: nothing to do.
		public override bool ShouldDoNow() => gene != null && base.ShouldDoNow();

		public override void Notify_IterationCompleted(Pawn billDoer, List<Thing> ingredients)
		{
			base.Notify_IterationCompleted(billDoer, ingredients);
			if (gene == null || billDoer?.Map == null)
			{
				return;
			}
			Genepack pack = (Genepack)ThingMaker.MakeThing(ThingDefOf.Genepack);
			pack.Initialize(new List<GeneDef> { gene });
			GenPlace.TryPlaceThing(pack, billDoer.Position, billDoer.Map, ThingPlaceMode.Near);
		}

		// The "choose gene" button lives on the bill's status line, below the row: the row's top line holds
		// vanilla's delete / copy / reorder buttons, which a button there would cover.
		private const float GeneButtonHeight = 26f;
		private const float GeneButtonWidth = 220f;

		protected override float StatusLineMinHeight => Math.Max(base.StatusLineMinHeight, GeneButtonHeight);

		public override void DoStatusLineInterface(UnityEngine.Rect rect)
		{
			float width = Math.Min(GeneButtonWidth, rect.width);
			var buttonRect = new UnityEngine.Rect(rect.x, rect.y, width, GeneButtonHeight);
			string label = gene == null ? "GM_ChooseGene".Translate().CapitalizeFirst() : $"{gene.LabelCap} ({"GM_Change".Translate()})";
			if (Widgets.ButtonText(buttonRect, label))
			{
				Find.WindowStack.Add(new Dialog_PickGene(this));
			}
			base.DoStatusLineInterface(new UnityEngine.Rect(rect.x + width + 6f, rect.y, rect.width - width - 6f, rect.height));
		}

		public override Bill Clone()
		{
			Bill_FabricateGene clone = (Bill_FabricateGene)base.Clone();
			clone.gene = gene;
			return clone;
		}

		public override void ExposeData()
		{
			base.ExposeData();
			Scribe_Defs.Look(ref gene, "gene");
		}
	}

	/// <summary>Ingredient counts depend on the bill's chosen gene.</summary>
	public class RecipeWorker_FabricateGene : RecipeWorker
	{
		public override float GetIngredientCount(IngredientCount ing, Bill bill)
		{
			if (bill is Bill_FabricateGene { gene: { } gene })
			{
				if (ing.filter.Allows(ThingDefOf.ArchiteCapsule))
				{
					return GeneFabrication.ArchiteCost(gene);
				}
				if (ing.filter.Allows(GMDefOf.Cumpilation_Cum))
				{
					return GeneFabrication.CumCost(gene);
				}
			}
			return base.GetIngredientCount(ing, bill);
		}
	}

	/// <summary>New bills for gene-fabrication recipes become Bill_FabricateGene, and the gene picker opens.</summary>
	[HarmonyPatch(typeof(BillUtility), nameof(BillUtility.MakeNewBill))]
	internal static class Patch_BillUtility_MakeNewBill
	{
		private static void Postfix(ref Bill __result, RecipeDef recipe)
		{
			if (recipe.Worker is not RecipeWorker_FabricateGene || __result is Bill_FabricateGene)
			{
				return;
			}
			var bill = new Bill_FabricateGene(recipe, __result.precept as Precept_ThingStyle);
			__result = bill;
			if (Current.ProgramState == ProgramState.Playing)
			{
				Find.WindowStack.Add(new Dialog_PickGene(bill));
			}
		}
	}
}
