namespace AppLogic;

public class VersionTecnicaException : Exception
{
    public int Codigo { get; }

    public VersionTecnicaException(int codigo, string mensaje, Exception innerException)
        : base(mensaje, innerException)
    {
        Codigo = codigo;
    }
}
