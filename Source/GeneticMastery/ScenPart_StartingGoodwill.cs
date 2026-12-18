using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace GeneticMastery
{
	/// <summary>
	/// Scenario part: when the game starts, every faction the player can have goodwill with starts at no more than
	/// <see cref="goodwill"/>. Only lowers goodwill: factions that already start lower (natural enemies) keep their
	/// value. Permanent enemies (pirates) and hidden factions are left alone; the game never lets their goodwill change.
	/// Runs once; after that goodwill moves as usual (gifts, quests, the slow drift toward natural goodwill).
	/// </summary>
	public class ScenPart_StartingGoodwill : ScenPart
	{
		public int goodwill = -50;

		private string? goodwillBuf;

		public override void ExposeData()
		{
			base.ExposeData();
			Scribe_Values.Look(ref goodwill, "goodwill", -50);
		}

		public override void DoEditInterface(Listing_ScenEdit listing)
		{
			Rect rect = listing.GetScenPartRect(this, RowHeight);
			Widgets.TextFieldNumeric(rect, ref goodwill, ref goodwillBuf, -100f, 100f);
		}

		public override string Summary(Scenario scen)
		{
			return "GM_ScenPart_StartingGoodwill".Translate(goodwill.ToStringWithSign());
		}

		public override void Randomize()
		{
			goodwill = Rand.RangeInclusive(-70, 30);
		}

		public override void PostGameStart()
		{
			Faction player = Faction.OfPlayer;
			foreach (Faction faction in Find.FactionManager.AllFactionsListForReading)
			{
				if (faction.IsPlayer || !faction.HasGoodwill || faction.def.permanentEnemy || faction.defeated)
				{
					continue;
				}
				FactionRelation? relation = faction.RelationWith(player, allowNull: true);
				if (relation == null || relation.baseGoodwill <= goodwill)
				{
					continue;
				}
				// Set both sides directly, as the game's own debug tool does: no messages or letters at game start.
				relation.baseGoodwill = Mathf.Clamp(goodwill, -100, 100);
				relation.CheckKindThresholds(faction, canSendLetter: false, null, GlobalTargetInfo.Invalid, out _);
				FactionRelation back = player.RelationWith(faction);
				back.baseGoodwill = relation.baseGoodwill;
				back.kind = relation.kind;
			}
		}
	}
}
