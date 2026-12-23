namespace AppLogic;

// Mantener el código SQL de este recorrido para distinguir disponibilidad y permisos.
public sealed class ColaAsignacionException : Exception
{
    public int Codigo { get; }
    public ColaAsignacionException(int codigo,string mensaje,Exception inner) : base(mensaje,inner) => Codigo=codigo;
}
