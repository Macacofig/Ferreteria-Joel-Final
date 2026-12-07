namespace MicroServicioVentas.Infraestructura.Mensajeria;

/// <summary>Configuración de la saga orquestada.</summary>
public sealed class OpcionesSaga
{
    /// <summary>Límite total en segundos que la petición HTTP espera la saga.</summary>
    public int LimiteSegundos { get; set; } = 35;

    /// <summary>Intervalo en segundos entre publicaciones del Outbox.</summary>
    public int IntervaloPublicacionSegundos { get; set; } = 1;

    /// <summary>Intervalo en segundos entre ciclos de recuperación de sagas.</summary>
    public int IntervaloRecuperacionSegundos { get; set; } = 30;

    /// <summary>Segundos que debe estar inactiva una saga para ser recuperada.</summary>
    public int SegundosAntesDeRecuperar { get; set; } = 20;

    /// <summary>Máximo de intentos de publicación de un evento Outbox.</summary>
    public int MaximoIntentos { get; set; } = 5;

    /// <summary>Tamaño del lote para Outbox y recuperación.</summary>
    public int TamanoLote { get; set; } = 20;
}