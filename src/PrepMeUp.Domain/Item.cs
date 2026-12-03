namespace PrepMeUp.Domain;

public class Item
{
    public Guid Id { get; init; }
    public required string Name { get; init; }
    public required ItemType Type { get; init; }
}