using SuperFantasyKingdom;

namespace SFKAccess.Screens.Game {
	/// <summary>
	/// A reward the game shows as a picture with a number: "2 Wood", "Evil Gaze", "Archer". Named
	/// from the reward's own data: the item, relic or unit it gives, or the resource and amount.
	/// </summary>
	internal static class Rewards {
		public static string Name(RewardOption option) {
			if (option == null) return null;
			var assets = AddressablesManager.Instance;
			try {
				switch (option) {
					case RewardOptionResource resource:
						return Loc.T("kingdom.buildsel.cost", new { amount = resource.GetAmount(), resource = Kingdom.ResourceIcons.Title(resource.type) });
					case RewardOptionItem item: {
						var it = assets != null ? assets.GetItem(item.itemIdentifier) : null;
						return it != null ? TextUtil.StripRichText(it.GetTitle()) : null;
					}
					case RewardOptionRelic relic: {
						var r = assets != null ? assets.GetRelic(relic.relicIdentifier) : null;
						return r != null ? TextUtil.StripRichText(r.GetTitle()) : null;
					}
					case RewardOptionUnit unit: {
						var u = assets != null ? assets.GetUnit(unit.entityIdentifier) : null;
						return u != null ? TextUtil.StripRichText(u.GetName()) : null;
					}
					case RewardOptionBossChest _:
						return Kingdom.ResourceIcons.Title(ResourceType.Chest);
				}
			} catch (System.Exception e) {
				LogOnce.Error("[rewards] " + option.GetType().Name, e);
			}
			// Anything else by its picture.
			var sprite = option.GetSprite();
			string word = sprite != null ? Kingdom.ResourceIcons.Name(sprite) : null;
			int amount = option.GetAmount();
			if (string.IsNullOrWhiteSpace(word)) return amount > 0 ? amount.ToString() : null;
			return amount > 0 ? Loc.T("kingdom.buildsel.cost", new { amount, resource = word }) : word;
		}
	}
}
