/// <summary>
/// Something that owns a chain of collected carts and can have it cut at a
/// vulnerable cart: a player's SnakeCartManager, or a scripted chain such as
/// the tutorial dummy. LeadingCartBattleController looks for it on the parents
/// of the vulnerable cart it hit.
/// </summary>
public interface ICartChainOwner
{
    /// <summary>
    /// Cuts the chain at this vulnerable cart: it and every cart behind it
    /// become loose. Returns how many carts came loose.
    /// </summary>
    int DetachFromVulnerableCart(ChainedCartManager vulnerableCart);
}
