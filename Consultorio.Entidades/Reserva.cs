using System;

namespace Consultorio.Entidades
{
    /// <summary>Reserva (cita). Incluye datos del JOIN con usuario y servicio para mostrar.</summary>
    public class Reserva
    {
        public int IdReserva { get; set; }
        public int IdUsuario { get; set; }
        public int IdServicio { get; set; }
        public DateTime FechaHora { get; set; }
        public string Estado { get; set; }

        // Datos informativos (vienen del JOIN)
        public string Usuario { get; set; }
        public string Correo { get; set; }
        public string Servicio { get; set; }
        public decimal Precio { get; set; }
        public int Duracion { get; set; }
        public DateTime FechaHoraFin { get; set; }
    }
}
