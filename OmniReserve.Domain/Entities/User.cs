using OmniReserve.Domain.Constants;
using OmniReserve.Domain.ValueObjects;

namespace OmniReserve.Domain.Entities;

public class User
{
    public Guid Id { get; private set; }
    public string FirstName { get; private set; }
    public string LastName { get; private set; }

    public EmailAddress Email { get; private set; }

    // El dominio fuerza la intención del diseño: Esto no es texto plano.
    public string PasswordHash { get; private set; }
    
    public string Role { get; private set; }
    
    // Propiedad de Navegación de Colección
    public ICollection<Reservation> Reservations { get; private set; } = new List<Reservation>();
    

    public User(string firstName, string lastName, EmailAddress email, string passwordHash, Role role)
    {
        if (string.IsNullOrWhiteSpace(firstName)) throw new ArgumentNullException(nameof(firstName));
        if (string.IsNullOrWhiteSpace(lastName)) throw new ArgumentNullException(nameof(lastName));
        ArgumentNullException.ThrowIfNull(email);
        if (string.IsNullOrWhiteSpace(passwordHash)) throw new ArgumentNullException(nameof(passwordHash));

        Id = Guid.NewGuid();
        FirstName = firstName;
        LastName = lastName;
        Email = email;
        PasswordHash = passwordHash;

        // Asignación por defecto de seguridad (Principle of Least Privilege)
        Role = Roles.Client;
    }

    // Método para casos de administración interna
    public void PromoteToAdmin()
    {
        Role = Roles.Admin;
    }
}