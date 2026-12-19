using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace GeneticMastery
{
	/// <summary>
	/// Gene picker for a fabrication bill, laid out like the vanilla xenotype editor: gene cards in a grid,
	/// grouped under collapsible category headers, with a search box and a bottom bar showing the choice and cost.
	/// </summary>
	public class Dialog_PickGene : Window
	{
		private const float HeaderHeight = 24f;
		private const float Gap = 4f;
		private const float BottomBarHeight = 44f;
		private const float CostLineHeight = 18f;
		private static readonly Vector2 GeneSize = GeneCreationDialogBase.GeneSize;
		// Same card as the vanilla xenotype editor (a biostats column, then the gene), plus a line for the fabrication cost.
		private static readonly Vector2 CardSize = new Vector2(34f + GeneSize.x + 8f, GeneSize.y + 8f + CostLineHeight);

		private readonly Bill_FabricateGene bill;
		private readonly List<(GeneCategoryDef category, List<GeneDef> genes)> groups;
		private readonly HashSet<GeneCategoryDef> collapsed = new HashSet<GeneCategoryDef>();
		private readonly QuickSearchWidget search = new QuickSearchWidget();
		private GeneDef? selected;
		private Vector2 scroll;
		private float viewHeight;

		public override Vector2 InitialSize => new Vector2(1000f, Mathf.Min(800f, UI.screenHeight - 40f));

		public Dialog_PickGene(Bill_FabricateGene bill)
		{
			this.bill = bill;
			selected = bill.gene;
			// Same order as the game's gene screens: categories by priority, genes by their order within a category.
			groups = GeneFabrication.GenesFor(bill.recipe)
				.Where(g => g.displayCategory != null)
				.GroupBy(g => g.displayCategory)
				.OrderByDescending(grp => grp.Key.displayPriorityInXenotype)
				.Select(grp => (grp.Key, grp.OrderBy(g => g.displayOrderInCategory).ThenBy(g => g.label).ToList()))
				.ToList();
			doCloseX = true;
			absorbInputAroundWindow = true;
			forcePause = true;
		}

		public override void DoWindowContents(Rect inRect)
		{
			Text.Font = GameFont.Medium;
			Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width * 0.6f, 35f), bill.recipe.LabelCap);
			Text.Font = GameFont.Small;
			search.OnGUI(new Rect(inRect.xMax - 250f, inRect.y + 4f, 250f, 26f));

			Rect outRect = new Rect(inRect.x, inRect.y + 42f, inRect.width, inRect.height - 42f - BottomBarHeight - 6f);
			Widgets.DrawMenuSection(outRect);
			Rect listRect = outRect.ContractedBy(6f);
			DrawGrid(listRect);

			DrawBottomBar(new Rect(inRect.x, inRect.yMax - BottomBarHeight, inRect.width, BottomBarHeight));
		}

		private void DrawGrid(Rect outRect)
		{
			Rect viewRect = new Rect(0f, 0f, outRect.width - 16f, viewHeight);
			int perRow = Mathf.Max(1, (int)((viewRect.width + Gap) / (CardSize.x + Gap)));
			Widgets.BeginScrollView(outRect, ref scroll, viewRect);
			float y = 0f;
			foreach (var (category, genes) in groups)
			{
				List<GeneDef> matching = search.filter.Active
					? genes.Where(g => search.filter.Matches(g.label)).ToList()
					: genes;
				if (matching.Count == 0)
				{
					continue;
				}

				// Category header; click to collapse.
				bool isCollapsed = collapsed.Contains(category) && !search.filter.Active;
				Rect header = new Rect(0f, y, viewRect.width, HeaderHeight);
				Widgets.DrawLightHighlight(header);
				Widgets.DrawHighlightIfMouseover(header);
				GUI.DrawTexture(new Rect(header.x + 2f, header.y + (header.height - 18f) / 2f, 18f, 18f),
					isCollapsed ? TexButton.Reveal : TexButton.Collapse);
				Text.Anchor = TextAnchor.MiddleLeft;
				Widgets.Label(new Rect(header.x + 24f, header.y, header.width - 24f, header.height),
					$"{category.LabelCap} ({matching.Count})");
				Text.Anchor = TextAnchor.UpperLeft;
				if (!search.filter.Active && Widgets.ButtonInvisible(header))
				{
					if (!collapsed.Remove(category))
					{
						collapsed.Add(category);
						SoundDefOf.TabClose.PlayOneShotOnCamera();
					}
					else
					{
						SoundDefOf.TabOpen.PlayOneShotOnCamera();
					}
				}
				y += HeaderHeight;
				if (isCollapsed)
				{
					y += Gap;
					continue;
				}
				GUI.color = Color.grey;
				Widgets.DrawLineHorizontal(0f, y, viewRect.width);
				GUI.color = Color.white;
				y += 6f;

				int rows = (matching.Count + perRow - 1) / perRow;
				for (int i = 0; i < matching.Count; i++)
				{
					Rect card = new Rect((i % perRow) * (CardSize.x + Gap), y + (i / perRow) * (CardSize.y + Gap), CardSize.x, CardSize.y);
					// Only draw cards inside the visible part: there can be hundreds of genes.
					if (card.yMax >= scroll.y && card.y <= scroll.y + outRect.height)
					{
						DrawCard(card, matching[i]);
					}
				}
				y += rows * (CardSize.y + Gap) + Gap * 2f;
			}
			viewHeight = y;
			Widgets.EndScrollView();
		}

		private void DrawCard(Rect card, GeneDef gene)
		{
			bool isSelected = selected == gene;
			Widgets.DrawOptionBackground(card, isSelected);

			// Complexity, metabolism and archites, exactly as the xenotype editor shows them.
			float x = card.x + 4f;
			GeneUIUtility.DrawBiostats(gene.biostatCpx, gene.biostatMet, gene.biostatArc, ref x, card.y, 4f);
			GeneUIUtility.DrawGeneDef(gene, new Rect(x, card.y + 4f, GeneSize.x, GeneSize.y), GeneType.Xenogene,
				() => GeneFabrication.CostText(gene), false, false, false);

			// What fabricating it costs.
			Rect costRect = new Rect(card.x, card.y + GeneSize.y + 6f, card.width, CostLineHeight);
			Text.Font = GameFont.Tiny;
			Text.Anchor = TextAnchor.MiddleCenter;
			GUI.color = isSelected ? ColoredText.TipSectionTitleColor : ColoredText.SubtleGrayColor;
			Widgets.Label(costRect, "GM_FabricationCostShort".Translate(GeneFabrication.CumCost(gene)));
			GUI.color = Color.white;
			Text.Anchor = TextAnchor.UpperLeft;
			Text.Font = GameFont.Small;

			if (Widgets.ButtonInvisible(card))
			{
				selected = gene;
				// Double click accepts straight away.
				if (Event.current.clickCount >= 2)
				{
					Accept();
				}
			}
		}

		private void DrawBottomBar(Rect bar)
		{
			const float buttonWidth = 140f;
			Rect info = new Rect(bar.x, bar.y, bar.width - buttonWidth * 2f - 20f, bar.height);
			Text.Anchor = TextAnchor.MiddleLeft;
			Widgets.Label(info, selected == null
				? "GM_PickGenePrompt".Translate().ToString()
				: $"{selected.LabelCap}  ·  {GeneFabrication.CostText(selected)}");
			Text.Anchor = TextAnchor.UpperLeft;

			if (Widgets.ButtonText(new Rect(bar.xMax - buttonWidth * 2f - 10f, bar.y + 4f, buttonWidth, bar.height - 8f), "Cancel".Translate()))
			{
				Close();
			}
			if (selected != null && Widgets.ButtonText(new Rect(bar.xMax - buttonWidth, bar.y + 4f, buttonWidth, bar.height - 8f), "Accept".Translate()))
			{
				Accept();
			}
		}

		private void Accept()
		{
			bill.gene = selected;
			Close();
		}
	}
}
