using Microsoft.Extensions.DependencyInjection;
using Recordatorios.Application;
using Recordatorios.Domain;

namespace Recordatorios.Api.Tests;

/// <summary>Verifica la raíz de composición con el contenedor real, no con objetos armados a mano.</summary>
public class ComposicionTests
{
    [Fact]
    public void AddApplication_RegistraLaPoliticaConLaTablaDelEnunciado()
    {
        using var proveedor = new ServiceCollection().AddApplication().BuildServiceProvider();

        var politica = proveedor.GetRequiredService<IPoliticaDeTransicion>();

        Assert.True(politica.RequiereRecordatorio(EstadoFactura.PrimerRecordatorio));
        Assert.True(politica.RequiereRecordatorio(EstadoFactura.SegundoRecordatorio));
        Assert.False(politica.RequiereRecordatorio(EstadoFactura.Activo));
        Assert.Equal(PoliticaDeTransicion.TablaDelEnunciado.Count, politica.EstadosEnRecordatorio.Count);
    }
}
