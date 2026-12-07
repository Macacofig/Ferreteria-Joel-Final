namespace MicroServicioVentas.Infraestructura.Fabricas;

/// <summary>
/// Creador abstracto del patrón Método de Fábrica. Cada creador concreto
/// decide qué adaptador de persistencia devolver; los casos de uso dependen
/// solo del puerto de dominio y nunca de las clases de MySQL.
/// </summary>
public abstract class CreadorRepositorio<TRepositorio>
{
    public abstract TRepositorio CrearRepositorio();
}
