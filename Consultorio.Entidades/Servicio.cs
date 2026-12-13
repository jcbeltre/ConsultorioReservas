namespace Consultorio.Entidades
{
    /// <summary>Servicio médico que se puede reservar (consulta general, odontología...).</summary>
    public class Servicio
    {
        public int IdServicio { get; set; }
        public string Nombre { get; set; }
        public string Descripcion { get; set; }
        public decimal Precio { get; set; }
        /// <summary>Duración en minutos.</summary>
        public int Duracion { get; set; }
        public bool Estado { get; set; }

        public string EstadoTexto => Estado ? "Activo" : "Inactivo";

        public override string ToString() => Nombre + " - " + Duracion + " min - RD$ " + Precio.ToString("N2");
    }
}
