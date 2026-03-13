namespace AtmApi.Domain.Entities;

public class Card
{
    public int Id { get; set; }
    public string CardNumber { get; set; } = string.Empty;
    public string PinHash { get; set; } = string.Empty;
    public bool IsBlocked { get; set; }
    public int FailedAttempts { get; set; }
    public int AccountId { get; set; }
    public Account Account { get; set; } = null!;
}
