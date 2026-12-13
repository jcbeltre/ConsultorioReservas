using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Threading.Tasks;
using Consultorio.Datos;
using Consultorio.Datos.Repositorios;
using Consultorio.Entidades;

namespace Consultorio.Negocio
{
    public class ReservaService
    {
        private readonly IReservaRepository _repo;
        private readonly IServicioRepository _servicios;
        private readonly INotificador _notificador;

        public ReservaService()
            : this(RepositorioFactory.CrearReservaRepository(),
                   RepositorioFactory.CrearServicioRepository(),
                   NotificadorFactory.Crear()) { }

        public ReservaService(IReservaRepository repo, IServicioRepository servicios, INotificador notificador)
        {
            _repo = repo;
            _servicios = servicios;
            _notificador = notificador;
        }

        // Horario de atención configurable en App.config
        public static int HoraApertura => LeerHora("Consultorio.HoraApertura", 8);
        public static int HoraCierre => LeerHora("Consultorio.HoraCierre", 18);

        /// <summary>Regla: fin de la reserva = inicio + duración del servicio.</summary>
        public static DateTime CalcularFin(DateTime inicio, int duracionMinutos) => inicio.AddMinutes(duracionMinutos);

        // ============================== CONSULTAS ==============================

        /// <summary>Administrador: todas. Cliente: solo las suyas.</summary>
        public List<Reserva> Listar(string estado = null, string filtro = null)
        {
            Seguridad.ExigirSesion();
            int? id = SesionActiva.Instancia.EsAdministrador ? (int?)null : Seguridad.UsuarioActual.IdUsuario;
            try { return _repo.Listar(id, estado, filtro); }
            catch (Exception ex) { throw Seguridad.Traducir(ex); }
        }

        /// <summary>
        /// Verifica disponibilidad antes de guardar. Devuelve las reservas con las que chocaría
        /// (lista vacía = disponible). Lanza NegocioException si la fecha/horario no es válido.
        /// </summary>
        public List<Reserva> VerificarDisponibilidad(int idServicio, DateTime inicio, int? idCliente = null, int? idReservaExcluir = null)
        {
            Seguridad.ExigirSesion();
            var actual = Seguridad.UsuarioActual;
            int? idUsuario = actual.EsAdministrador ? idCliente : actual.IdUsuario;

            int duracion;
            if (idReservaExcluir.HasValue)
                duracion = ObtenerPropia(idReservaExcluir.Value).Duracion;
            else
                duracion = ObtenerServicioActivo(idServicio).Duracion;

            ValidarHorario(inicio, duracion);
            try { return _repo.Conflictos(idServicio, inicio, idUsuario, idReservaExcluir); }
            catch (Exception ex) { throw Seguridad.Traducir(ex); }
        }

        // ============================== OPERACIONES ==============================

        /// <summary>
        /// Crea una reserva. Si el usuario es Cliente, se ignora idCliente y se usa su propio Id.
        /// La disponibilidad se valida otra vez en sp_RegistrarReserva (dentro de una transacción).
        /// </summary>
        public Reserva Crear(int idServicio, DateTime inicio, int? idCliente = null)
        {
            Seguridad.ExigirSesion();
            var actual = Seguridad.UsuarioActual;
            int idUsuario = actual.EsAdministrador ? (idCliente ?? 0) : actual.IdUsuario;
            if (idUsuario <= 0) throw new NegocioException("Seleccione el paciente para la reserva.");

            var servicio = ObtenerServicioActivo(idServicio);
            ValidarHorario(inicio, servicio.Duracion);

            try
            {
                int id = _repo.Registrar(idUsuario, idServicio, inicio);
                return _repo.ObtenerPorId(id);
            }
            catch (Exception ex) { throw Seguridad.Traducir(ex); }
        }

        public Reserva Reprogramar(int idReserva, DateTime nuevoInicio)
        {
            var r = ObtenerPropia(idReserva);
            ExigirConfirmada(r);
            if (r.FechaHora == nuevoInicio)
                throw new NegocioException("La nueva fecha/hora es igual a la actual.");
            ValidarHorario(nuevoInicio, r.Duracion);

            try
            {
                _repo.Modificar(idReserva, nuevoInicio, null);
                return _repo.ObtenerPorId(idReserva);
            }
            catch (Exception ex) { throw Seguridad.Traducir(ex); }
        }

        /// <summary>Cancela sin borrar el registro (libera el horario).</summary>
        public Reserva Cancelar(int idReserva)
        {
            var r = ObtenerPropia(idReserva);
            ExigirConfirmada(r);
            try
            {
                _repo.Modificar(idReserva, null, EstadosReserva.Cancelada);
                return _repo.ObtenerPorId(idReserva);
            }
            catch (Exception ex) { throw Seguridad.Traducir(ex); }
        }

        /// <summary>Marca la cita como atendida (solo administrador).</summary>
        public Reserva Completar(int idReserva)
        {
            Seguridad.ExigirAdministrador();
            var r = ObtenerPropia(idReserva);
            ExigirConfirmada(r);
            try
            {
                _repo.Modificar(idReserva, null, EstadosReserva.Completada);
                return _repo.ObtenerPorId(idReserva);
            }
            catch (Exception ex) { throw Seguridad.Traducir(ex); }
        }

        /// <summary>Envía el correo de confirmación/reprogramación/cancelación.</summary>
        public Task<string> NotificarAsync(Reserva r, string accion) => _notificador.EnviarAsync(r, accion);

        // ============================== REPORTES ==============================

        public ResumenReporte Reporte(DateTime desde, DateTime hasta, int? idUsuario, string estado)
        {
            Seguridad.ExigirSesion();
            if (hasta.Date < desde.Date)
                throw new NegocioException("La fecha final no puede ser menor que la fecha inicial.");

            // Un cliente solo puede ver su propio historial
            if (!SesionActiva.Instancia.EsAdministrador) idUsuario = Seguridad.UsuarioActual.IdUsuario;

            try { return new ResumenReporte(_repo.Reporte(idUsuario, desde, hasta, estado)); }
            catch (Exception ex) { throw Seguridad.Traducir(ex); }
        }

        // ============================== VALIDACIONES ==============================

        private Servicio ObtenerServicioActivo(int idServicio)
        {
            Servicio s;
            try { s = _servicios.ObtenerPorId(idServicio); }
            catch (Exception ex) { throw Seguridad.Traducir(ex); }
            if (s == null) throw new NegocioException("Seleccione un servicio válido.");
            if (!s.Estado) throw new NegocioException("El servicio está inactivo y no admite nuevas reservas.");
            return s;
        }

        public static void ValidarHorario(DateTime inicio, int duracion)
        {
            if (inicio <= DateTime.Now)
                throw new NegocioException("No se puede reservar en una fecha u hora pasada.");
            if (inicio > DateTime.Now.AddMonths(6))
                throw new NegocioException("Solo se aceptan reservas con hasta 6 meses de anticipación.");

            var fin = CalcularFin(inicio, duracion);
            if (inicio.Hour < HoraApertura || fin > inicio.Date.AddHours(HoraCierre))
                throw new NegocioException(string.Format(
                    "La cita debe estar dentro del horario de atención ({0:00}:00 a {1:00}:00). Esta terminaría a las {2:hh:mm tt}.",
                    HoraApertura, HoraCierre, fin));
            if (inicio.DayOfWeek == DayOfWeek.Sunday)
                throw new NegocioException("El consultorio no atiende los domingos.");
        }

        private Reserva ObtenerPropia(int idReserva)
        {
            Seguridad.ExigirSesion();
            Reserva r;
            try { r = _repo.ObtenerPorId(idReserva); }
            catch (Exception ex) { throw Seguridad.Traducir(ex); }

            if (r == null) throw new NegocioException("La reserva no existe.");
            if (!SesionActiva.Instancia.EsAdministrador && r.IdUsuario != Seguridad.UsuarioActual.IdUsuario)
                throw new NegocioException("Solo puede modificar sus propias reservas.");
            return r;
        }

        private static void ExigirConfirmada(Reserva r)
        {
            if (r.Estado != EstadosReserva.Confirmada)
                throw new NegocioException("Solo se pueden modificar reservas Confirmadas. Esta está " + r.Estado + ".");
        }

        private static int LeerHora(string clave, int defecto)
        {
            int h;
            return int.TryParse(ConfigurationManager.AppSettings[clave], out h) && h >= 0 && h <= 24 ? h : defecto;
        }
    }

    /// <summary>Indicadores calculados para FrmReportes.</summary>
    public class ResumenReporte
    {
        public List<Reserva> Detalle { get; }
        public int Total => Detalle.Count;
        public int Confirmadas => Detalle.Count(r => r.Estado == EstadosReserva.Confirmada);
        public int Canceladas => Detalle.Count(r => r.Estado == EstadosReserva.Cancelada);
        public int Completadas => Detalle.Count(r => r.Estado == EstadosReserva.Completada);
        public decimal PorcentajeCancelacion => Total == 0 ? 0 : Math.Round(Canceladas * 100m / Total, 1);
        /// <summary>Ingresos estimados = reservas no canceladas.</summary>
        public decimal IngresosEstimados => Detalle.Where(r => r.Estado != EstadosReserva.Cancelada).Sum(r => r.Precio);

        public ResumenReporte(List<Reserva> detalle) { Detalle = detalle ?? new List<Reserva>(); }

        /// <summary>Cantidad de reservas por servicio, separado por estado (para el gráfico).</summary>
        public List<KeyValuePair<string, int[]>> PorServicio() =>
            Detalle.GroupBy(r => r.Servicio)
                   .OrderBy(g => g.Key)
                   .Select(g => new KeyValuePair<string, int[]>(g.Key, new[]
                   {
                       g.Count(r => r.Estado == EstadosReserva.Confirmada),
                       g.Count(r => r.Estado == EstadosReserva.Completada),
                       g.Count(r => r.Estado == EstadosReserva.Cancelada)
                   }))
                   .ToList();
    }
}
