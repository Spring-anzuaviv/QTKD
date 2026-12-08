namespace QTKD.Api.Entities;

public class Customer
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public CustomerStatus Status { get; set; } = CustomerStatus.Active;

    public ICollection<Contract> Contracts { get; set; } = new List<Contract>();
}
