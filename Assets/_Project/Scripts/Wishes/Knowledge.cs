/// <summary>
/// What the player knows of a ball or of a machine.
/// </summary>
public enum Knowledge
{
    /// <summary>Nothing never spoke of it. The journal shows a question mark.</summary>
    Hidden,

    /// <summary>Nothing spoke of it, or gave it, but the player cannot have it yet or never had it. It is there, in grey.</summary>
    Hinted,

    /// <summary>The player had it, or can craft it.</summary>
    Known
}

/// <summary>
/// Something that the player just got, for the notice under the score.
/// </summary>
public readonly struct News
{
    public readonly ItemData Item;
    public readonly Knowledge Knowledge;

    /// <summary>Whether it is a slot of the shop that opened. Else it is a page of the journal.</summary>
    public readonly bool IsInShop;

    public News(ItemData item, Knowledge knowledge, bool isInShop)
    {
        Item = item;
        Knowledge = knowledge;
        IsInShop = isInShop;
    }
}
