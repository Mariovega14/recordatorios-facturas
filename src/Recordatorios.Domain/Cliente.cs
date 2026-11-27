namespace Recordatorios.Domain;

/// <summary>Cliente al que se le envían los recordatorios.</summary>
public sealed class Cliente
{
    public Cliente(string id, string nombre, string email)
    {
        Id = id;
        Nombre = nombre;
        Email = email;
    }

    public string Id { get; }
    public string Nombre { get; }
    public string Email { get; }
}
