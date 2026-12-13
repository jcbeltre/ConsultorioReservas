using System;
using System.Collections.Generic;
using Consultorio.Datos;
using Consultorio.Datos.Repositorios;
using Consultorio.Entidades;

namespace Consultorio.Negocio
{
    public class UsuarioService
    {
        private readonly IUsuarioRepository _repo;

        public UsuarioService() : this(RepositorioFactory.CrearUsuarioRepository()) { }
        public UsuarioService(IUsuarioRepository repo) { _repo = repo; }

        /// <summary>Valida credenciales y abre la sesión (Singleton).</summary>
        public Usuario IniciarSesion(string correo, string contrasena)
        {
            if (string.IsNullOrWhiteSpace(correo) || string.IsNullOrEmpty(contrasena))
                throw new NegocioException("Ingrese su correo y contraseña.");

            try
            {
                var usuario = _repo.Login(correo.Trim(), Seguridad.HashSha256(contrasena));
                if (usuario == null)
                    throw new NegocioException("Correo o contraseña incorrectos.");
                if (!usuario.Estado)
                    throw new NegocioException("Su usuario está desactivado. Contacte al administrador.");

                SesionActiva.Instancia.Iniciar(usuario);
                return usuario;
            }
            catch (Exception ex) { throw Seguridad.Traducir(ex); }
        }

        public void CerrarSesion() => SesionActiva.Instancia.Cerrar();

        /// <summary>Registro rápido desde el login: siempre crea un Cliente.</summary>
        public int RegistrarCliente(string nombre, string correo, string contrasena, string confirmacion)
        {
            if (contrasena != confirmacion)
                throw new NegocioException("Las contraseñas no coinciden.");
            var u = new Usuario { Nombre = nombre, Correo = correo, Rol = Roles.Cliente, Estado = true };
            return Crear(u, contrasena);
        }

        public List<Usuario> Listar(string filtro = null)
        {
            Seguridad.ExigirAdministrador();
            try { return _repo.Listar(filtro); }
            catch (Exception ex) { throw Seguridad.Traducir(ex); }
        }

        /// <summary>Lista de clientes activos (para que el administrador reserve a nombre de alguien).</summary>
        public List<Usuario> ListarClientesActivos()
        {
            Seguridad.ExigirAdministrador();
            try { return _repo.Listar().FindAll(u => u.Estado && u.Rol == Roles.Cliente); }
            catch (Exception ex) { throw Seguridad.Traducir(ex); }
        }

        /// <summary>Crea o actualiza un usuario (solo administrador).</summary>
        public void Guardar(Usuario u, string contrasena)
        {
            Seguridad.ExigirAdministrador();
            if (u.IdUsuario == 0)
            {
                Crear(u, contrasena);
                return;
            }

            Validar(u);
            string hash = null;
            if (!string.IsNullOrEmpty(contrasena))
            {
                if (!Seguridad.ContrasenaSegura(contrasena))
                    throw new NegocioException("La contraseña debe tener al menos 6 caracteres, con letras y números.");
                hash = Seguridad.HashSha256(contrasena);
            }

            var actual = Seguridad.UsuarioActual;
            if (u.IdUsuario == actual.IdUsuario && (!u.Estado || u.Rol != Roles.Administrador))
                throw new NegocioException("No puede desactivarse ni quitarse el rol de administrador a sí mismo.");

            try { _repo.Actualizar(u, hash); }
            catch (Exception ex) { throw Seguridad.Traducir(ex); }
        }

        public void CambiarEstado(int idUsuario, bool activo)
        {
            Seguridad.ExigirAdministrador();
            if (idUsuario == Seguridad.UsuarioActual.IdUsuario && !activo)
                throw new NegocioException("No puede desactivar su propio usuario.");
            try { _repo.CambiarEstado(idUsuario, activo); }
            catch (Exception ex) { throw Seguridad.Traducir(ex); }
        }

        private int Crear(Usuario u, string contrasena)
        {
            Validar(u);
            if (!Seguridad.ContrasenaSegura(contrasena))
                throw new NegocioException("La contraseña debe tener al menos 6 caracteres, con letras y números.");

            u.Contrasena = Seguridad.HashSha256(contrasena);
            try { return _repo.Insertar(u); }
            catch (Exception ex) { throw Seguridad.Traducir(ex); }
        }

        private static void Validar(Usuario u)
        {
            u.Nombre = u.Nombre?.Trim();
            u.Correo = u.Correo?.Trim().ToLowerInvariant();

            if (string.IsNullOrWhiteSpace(u.Nombre) || u.Nombre.Length < 3)
                throw new NegocioException("El nombre debe tener al menos 3 caracteres.");
            if (u.Nombre.Length > 100)
                throw new NegocioException("El nombre no puede superar 100 caracteres.");
            if (!Seguridad.CorreoValido(u.Correo))
                throw new NegocioException("El correo electrónico no es válido.");
            if (Array.IndexOf(Roles.Todos, u.Rol) < 0)
                throw new NegocioException("Rol no válido.");
        }
    }
}
