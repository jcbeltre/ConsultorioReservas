using System;

namespace Consultorio.Negocio
{
    /// <summary>Regla de negocio incumplida. El mensaje se muestra tal cual al usuario.</summary>
    public class NegocioException : Exception
    {
        public NegocioException(string mensaje, Exception interna = null) : base(mensaje, interna) { }
    }
}
