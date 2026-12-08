using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace GeneticMastery
{
	/// <summary>Cost rules for synthesising a gene. See docs/DESIGN.md section 2.</summary>
	public static class GeneSynthesis
	{
		public const int CumPerComplexity = 100;

		/// <summary>Complexity x 100 cum; genes with complexity 0 or less still cost 100.</summary>
		public static int CumCost(GeneDef gene) => Math.Max(1, gene.biostatCpx) * CumPerComplexity;

		public static int ArchiteCost(GeneDef gene) => Math.Max(0, gene.biostatArc);

		public static bool IsArchite(GeneDef gene) => gene.biostatArc > 0;

		/// <summary>Every gene the given recipe can make, in the order the game's gene screens use.</summary>
		public static IEnumerable<GeneDef> GenesFor(RecipeDef recipe)
		{
			bool archite = recipe.GetModExtension<GeneSynthesisRecipeExtension>()?.archite ?? false;
			return DefDatabase<GeneDef>.AllDefsListForReading
				.Where(g => IsArchite(g) == archite)
				.OrderByDescending(g => g.displayCategory?.displayPriorityInXenotype ?? 0f)
				.ThenBy(g => g.displayOrderInCategory)
				.ThenBy(g => g.label);
		}
	}

	/// <summary>Marks a recipe as gene synthesis; archite recipes list (and charge for) archite genes only.</summary>
	public class GeneSynthesisRecipeExtension : DefModExtension
	{
		public bool archite;
	}

	/// <summary>A production bill that remembers which gene to synthesise.</summary>
	public class Bill_SynthesizeGene : Bill_Production
	{
		public GeneDef? gene;

		public Bill_SynthesizeGene() { }

		public Bill_SynthesizeGene(RecipeDef recipe, Precept_ThingStyle? precept = null) : base(recipe, precept) { }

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

		// Bill details window: a "choose gene" button above the usual repeat settings.
		protected override void DoConfigInterface(Rect baseRect, Color baseColor)
		{
			Rect buttonRect = new Rect(baseRect.x, baseRect.y, baseRect.width, 30f);
			string label = gene == null ? "GM_ChooseGene".Translate().CapitalizeFirst() : $"{gene.LabelCap} ({"GM_Change".Translate()})";
			if (Widgets.ButtonText(buttonRect, label))
			{
				Find.WindowStack.Add(new Dialog_PickGene(this));
			}
			base.DoConfigInterface(new Rect(baseRect.x, baseRect.y + 36f, baseRect.width, baseRect.height - 36f), baseColor);
		}

		public override Bill Clone()
		{
			Bill_SynthesizeGene clone = (Bill_SynthesizeGene)base.Clone();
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
	public class RecipeWorker_SynthesizeGene : RecipeWorker
	{
		public override float GetIngredientCount(IngredientCount ing, Bill bill)
		{
			if (bill is Bill_SynthesizeGene { gene: { } gene })
			{
				if (ing.filter.Allows(ThingDefOf.ArchiteCapsule))
				{
					return GeneSynthesis.ArchiteCost(gene);
				}
				if (ing.filter.Allows(GMDefOf.Cumpilation_Cum))
				{
					return GeneSynthesis.CumCost(gene);
				}
			}
			return base.GetIngredientCount(ing, bill);
		}
	}

	/// <summary>New bills for gene-synthesis recipes become Bill_SynthesizeGene, and the gene picker opens.</summary>
	[HarmonyPatch(typeof(BillUtility), nameof(BillUtility.MakeNewBill))]
	internal static class Patch_BillUtility_MakeNewBill
	{
		private static void Postfix(ref Bill __result, RecipeDef recipe)
		{
			if (recipe.Worker is not RecipeWorker_SynthesizeGene || __result is Bill_SynthesizeGene)
			{
				return;
			}
			Bill_SynthesizeGene bill = new Bill_SynthesizeGene(recipe, __result.precept as Precept_ThingStyle);
			__result = bill;
			if (Current.ProgramState == ProgramState.Playing)
			{
				Find.WindowStack.Add(new Dialog_PickGene(bill));
			}
		}
	}

	/// <summary>Searchable list of genes for a synthesis bill, drawn like the game's own gene screens.</summary>
	public class Dialog_PickGene : Window
	{
		private const float RowHeight = 76f;
		private const float GeneSize = 68f;

		private readonly Bill_SynthesizeGene bill;
		private readonly List<GeneDef> allGenes;
		private readonly QuickSearchWidget search = new QuickSearchWidget();
		private List<GeneDef> shown;
		private Vector2 scroll;

		public override Vector2 InitialSize => new Vector2(640f, 720f);

		public Dialog_PickGene(Bill_SynthesizeGene bill)
		{
			this.bill = bill;
			allGenes = GeneSynthesis.GenesFor(bill.recipe).ToList();
			shown = allGenes;
			doCloseX = true;
			closeOnClickedOutside = true;
			absorbInputAroundWindow = true;
			forcePause = true;
		}

		public override void DoWindowContents(Rect inRect)
		{
			Text.Font = GameFont.Medium;
			Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width, 35f), bill.recipe.LabelCap);
			Text.Font = GameFont.Small;

			search.OnGUI(new Rect(inRect.x, inRect.y + 40f, inRect.width, 30f), () =>
				shown = allGenes.Where(g => search.filter.Matches(g.label) || search.filter.Matches(g.defName)).ToList());

			Rect outRect = new Rect(inRect.x, inRect.y + 78f, inRect.width, inRect.height - 78f);
			Rect viewRect = new Rect(0f, 0f, outRect.width - 16f, shown.Count * RowHeight);
			Widgets.BeginScrollView(outRect, ref scroll, viewRect);
			for (int i = 0; i < shown.Count; i++)
			{
				float y = i * RowHeight;
				// Only draw rows inside the visible window: there can be hundreds of genes.
				if (y + RowHeight < scroll.y || y > scroll.y + outRect.height)
				{
					continue;
				}
				DrawRow(new Rect(0f, y, viewRect.width, RowHeight - 4f), shown[i]);
			}
			Widgets.EndScrollView();
		}

		private void DrawRow(Rect row, GeneDef gene)
		{
			if (bill.gene == gene)
			{
				Widgets.DrawHighlightSelected(row);
			}
			Widgets.DrawHighlightIfMouseover(row);

			GeneUIUtility.DrawGeneDef(gene, new Rect(row.x + 4f, row.y + 2f, GeneSize, GeneSize), GeneType.Xenogene, null, true, false, false);

			Rect text = new Rect(row.x + GeneSize + 14f, row.y + 6f, row.width - GeneSize - 18f, row.height - 8f);
			Widgets.Label(new Rect(text.x, text.y, text.width, 24f), gene.LabelCap);
			string cost = "GM_SynthesisCost".Translate(GeneSynthesis.CumCost(gene));
			if (GeneSynthesis.IsArchite(gene))
			{
				cost += ", " + "GM_SynthesisArchiteCost".Translate(GeneSynthesis.ArchiteCost(gene));
			}
			GUI.color = Color.gray;
			Widgets.Label(new Rect(text.x, text.y + 24f, text.width, 22f),
				$"{gene.displayCategory?.LabelCap}  ·  {"GM_Complexity".Translate()} {gene.biostatCpx}  ·  {"GM_Metabolism".Translate()} {gene.biostatMet}");
			GUI.color = Color.white;
			Widgets.Label(new Rect(text.x, text.y + 44f, text.width, 22f), cost);

			TooltipHandler.TipRegion(row, gene.DescriptionFull);
			if (Widgets.ButtonInvisible(row))
			{
				bill.gene = gene;
				Close();
			}
		}
	}
}
