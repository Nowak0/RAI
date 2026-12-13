using TransitRadar.Domain.ValueObjects;

namespace TransitRadar.Domain.Entities;

public class User
{
    private readonly List<Watchpoint> _watchpoints = new();

    public Guid Id { get; private set; }
    public UserName UserName { get; private set; }
    public string PasswordHash { get; private set; }
    public DateTime LastLogonDate { get; private set; }
    public IReadOnlyCollection<Watchpoint> Watchpoints => _watchpoints.AsReadOnly();

    private User()
    {
        UserName = null!;
        PasswordHash = string.Empty;
    }

    public User(Guid id, UserName userName, string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new ArgumentException("Skrót hasła nie może być pusty.", nameof(passwordHash));
        }

        Id = id;
        UserName = userName;
        PasswordHash = passwordHash;
        LastLogonDate = DateTime.UtcNow;
    }

    public void RegisterLogon() => LastLogonDate = DateTime.UtcNow;
}
