using System.Net.Mail;
using Recordatorios.Application.Abstracciones;
using Recordatorios.Application.Errores;
using Recordatorios.Domain;

namespace Recordatorios.Application.CasosDeUso;

/// <summary>Permite que quien prueba la aplicación se registre con su propio correo.</summary>
public sealed class CrearCliente(IClienteRepository clientes)
{
    public async Task<Cliente> EjecutarAsync(string? nombre, string? email, CancellationToken cancellationToken = default)
    {
        var nombreLimpio = nombre?.Trim();
        var emailLimpio = email?.Trim().ToLowerInvariant();

        if (string.IsNullOrEmpty(nombreLimpio))
        {
            throw new ValidacionException("El nombre es obligatorio.");
        }

        if (string.IsNullOrEmpty(emailLimpio) || !EsEmailValido(emailLimpio))
        {
            throw new ValidacionException("El correo no tiene un formato válido.");
        }

        if (await clientes.ObtenerPorEmailAsync(emailLimpio, cancellationToken) is not null)
        {
            throw new ValidacionException("Ya existe un cliente con ese correo.");
        }

        return await clientes.CrearAsync(nombreLimpio, emailLimpio, cancellationToken);
    }

    private static bool EsEmailValido(string email) =>
        MailAddress.TryCreate(email, out var direccion) && direccion.Address == email;
}
