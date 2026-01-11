namespace LiveListsServer.Models;

public class ShoppingItem
{
    public int Id { get; set; }
    public Guid ClientId { get; set; } = Guid.NewGuid();
    public int ShoppingListId { get; set; }
    public string Text { get; set; } = string.Empty;
    public bool IsChecked { get; set; } = false;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ShoppingList? ShoppingList { get; set; }
}
