namespace Cartouchier.Models;

/// <summary>Une page = une grille 4 x 4 de 16 cartouches.</summary>
public sealed class Page
{
    public const int Columns = 4;
    public const int Rows = 4;
    public const int CartCount = Columns * Rows;

    public string Name { get; set; } = "Page";

    public List<Cart> Carts { get; set; } = new();

    public Page() { }

    public Page(string name)
    {
        Name = name;
        Normalize();
    }

    /// <summary>Garantit exactement 16 cartouches non nulles, valides.</summary>
    public void Normalize()
    {
        if (string.IsNullOrWhiteSpace(Name)) Name = "Page";
        Carts ??= new List<Cart>();
        for (int i = 0; i < Carts.Count; i++) Carts[i] ??= new Cart();
        while (Carts.Count < CartCount) Carts.Add(new Cart());
        if (Carts.Count > CartCount) Carts.RemoveRange(CartCount, Carts.Count - CartCount);
        foreach (var c in Carts) c.Normalize();
    }
}
