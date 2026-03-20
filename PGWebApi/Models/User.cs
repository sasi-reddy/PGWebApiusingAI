namespace PGWebApi.Models;

public class User
{
    public string Id { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Surname { get; set; } = string.Empty;

    public string PhoneNumber { get; set; } = string.Empty;

    public string Address { get; set; } = string.Empty;

    public string? AadharImagePath { get; set; }

    public bool IsPaid { get; set; } = false;

    public DateTime JoinDate { get; set; } = DateTime.UtcNow;

    public DateTime? NextPaymentDate { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
