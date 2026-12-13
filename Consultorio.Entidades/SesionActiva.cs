using System;

namespace Consultorio.Entidades
{
    /// <summary>
    /// PATRÓN SINGLETON: una única instancia que guarda el usuario autenticado
    /// durante toda la ejecución. Thread-safe con Lazy&lt;T&gt;.
    /// </summary>
    public sealed class SesionActiva
    {
        private static readonly Lazy<SesionActiva> _instancia =
            new Lazy<SesionActiva>(() => new SesionActiva());

        public static SesionActiva Instancia => _instancia.Value;

        private SesionActiva() { }

        public Usuario Usuario { get; private set; }
        public DateTime? Inicio { get; private set; }

        public bool HaySesion => Usuario != null;
        public bool EsAdministrador => Usuario != null && Usuario.EsAdministrador;

        public void Iniciar(Usuario usuario)
        {
            Usuario = usuario ?? throw new ArgumentNullException(nameof(usuario));
            Inicio = DateTime.Now;
        }

        public void Cerrar()
        {
            Usuario = null;
            Inicio = null;
        }
    }
}
