namespace FoodShareUSA.Models;

public sealed record CrewDto(Guid Id, string Name, IReadOnlyList<string> Members, DateTimeOffset CreatedAt)
{
    public string MembersText => string.Join(Environment.NewLine, Members);
}
