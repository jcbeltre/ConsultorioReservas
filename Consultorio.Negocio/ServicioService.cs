using System;
using System.Collections.Generic;
using Consultorio.Datos;
using Consultorio.Datos.Repositorios;
using Consultorio.Entidades;

namespace Consultorio.Negocio
{
    public class ServicioService
    {
        private readonly IServicioRepository _repo;

        public ServicioService() : this(RepositorioFactory.CrearServicioRepository()) { }
        public ServicioService(IServicioRepository repo) { _repo = repo; }

        /// <summary>Regla: solo los servicios activos se ofrecen para nuevas reservas.</summary>
        public List<Servicio> ListarActivos()
        {
            try { return _repo.Listar(soloActivos: true); }
            catch (Exception ex) { throw Seguridad.Traducir(ex); }
        }

        public List<Servicio> Listar(string filtro = null)
        {
            Seguridad.ExigirAdministrador();
            try { return _repo.Listar(false, filtro); }
            catch (Exception ex) { throw Seguridad.Traducir(ex); }
        }

        public void Guardar(Servicio s)
        {
            Seguridad.ExigirAdministrador();
            s.Nombre = s.Nombre?.Trim();
            s.Descripcion = string.IsNullOrWhiteSpace(s.Descripcion) ? null : s.Descripcion.Trim();

            if (string.IsNullOrWhiteSpace(s.Nombre))
                throw new NegocioException("El nombre del servicio es obligatorio.");
            if (s.Nombre.Length > 100)
                throw new NegocioException("El nombre no puede superar 100 caracteres.");
            if (s.Descripcion != null && s.Descripcion.Length > 250)
                throw new NegocioException("La descripción no puede superar 250 caracteres.");
            if (s.Precio < 0)
                throw new NegocioException("El precio no puede ser negativo.");
            if (s.Duracion <= 0)
                throw new NegocioException("La duración debe ser mayor que 0 minutos.");
            if (s.Duracion > 480)
                throw new NegocioException("La duración no puede superar 8 horas (480 minutos).");

            try
            {
                if (s.IdServicio == 0) s.IdServicio = _repo.Insertar(s);
                else _repo.Actualizar(s);
            }
            catch (Exception ex) { throw Seguridad.Traducir(ex); }
        }

        public void CambiarEstado(Servicio s, bool activo)
        {
            s.Estado = activo;
            Guardar(s);
        }

        public void Eliminar(int idServicio)
        {
            Seguridad.ExigirAdministrador();
            try { _repo.Eliminar(idServicio); }
            catch (Exception ex) { throw Seguridad.Traducir(ex); }
        }
    }
}
