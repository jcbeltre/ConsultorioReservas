using System;
using System.Drawing;
using System.Windows.Forms;
using Consultorio.Entidades;
using Consultorio.Negocio;

namespace Consultorio.Presentacion.Formularios
{
    /// <summary>CRUD de usuarios y asignación de roles (solo Administrador).</summary>
    public class FrmUsuarios : Form
    {
        private readonly UsuarioService _usuarios = new UsuarioService();
        private readonly TextBox txtNombre, txtCorreo, txtContrasena, txtBuscar;
        private readonly ComboBox cboRol;
        private readonly CheckBox chkActivo;
        private readonly Label lblModo, lblAyuda;
        private readonly Button btnEstado;
        private readonly DataGridView grid;
        private readonly Paginador<Usuario> paginador;
        private readonly ErrorProvider errores = new ErrorProvider { BlinkStyle = ErrorBlinkStyle.NeverBlink };
        private Usuario _actual;

        public FrmUsuarios()
        {
            Tema.AplicarFormulario(this);
            Seguridad.ExigirAdministrador();

            var izquierda = Tema.CrearTarjeta(DockStyle.Left);
            izquierda.Width = 330;
            var col = Tema.ColumnaCampos();
            izquierda.Controls.Add(col);

            lblModo = new Label { Text = "Nuevo usuario", Font = Tema.Subtitulo, ForeColor = Tema.Primario, AutoSize = true };
            col.Controls.Add(lblModo);
            txtNombre = Tema.Campo(col, "Nombre completo *", Tema.Texto_(100), 290);
            txtCorreo = Tema.Campo(col, "Correo electrónico *", Tema.Texto_(120), 290);
            txtContrasena = Tema.Campo(col, "Contraseña", Tema.Texto_(50), 290);
            txtContrasena.UseSystemPasswordChar = true;
            lblAyuda = new Label { AutoSize = false, Width = 290, Height = 32, Font = Tema.Pequena, ForeColor = Tema.TextoSuave };
            col.Controls.Add(lblAyuda);
            cboRol = Tema.Campo(col, "Rol *", new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList }, 290);
            cboRol.Items.AddRange(Roles.Todos);
            chkActivo = new CheckBox { Text = "Usuario activo", Checked = true, AutoSize = true, Margin = new Padding(0, 10, 0, 14) };
            col.Controls.Add(chkActivo);

            col.Controls.Add(Tema.Boton("💾 Guardar", Tema.Primario, Guardar, 290));
            btnEstado = Tema.Boton("Desactivar", Tema.Advertencia, CambiarEstado, 290);
            col.Controls.Add(btnEstado);
            col.Controls.Add(Tema.BotonSecundario("Nuevo / Limpiar", (s, e) => Limpiar(), 290));

            var derecha = Tema.CrearTarjeta();
            var filtros = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 48 };
            filtros.Controls.Add(new Label { Text = "Buscar:", AutoSize = true, Margin = new Padding(0, 8, 6, 0), ForeColor = Tema.TextoSuave });
            txtBuscar = new TextBox { Width = 260, BorderStyle = BorderStyle.FixedSingle, Margin = new Padding(0, 4, 0, 0) };
            filtros.Controls.Add(txtBuscar);

            grid = Tema.Grid();
            Tema.Columna(grid, "IdUsuario", "#", 30, null, DataGridViewContentAlignment.MiddleCenter);
            Tema.Columna(grid, "Nombre", "Nombre", 140);
            Tema.Columna(grid, "Correo", "Correo", 160);
            Tema.Columna(grid, "Rol", "Rol", 80);
            Tema.Columna(grid, "EstadoTexto", "Estado", 60);
            Tema.ColorearEstados(grid, "EstadoTexto");
            paginador = new Paginador<Usuario>(grid);

            derecha.Controls.Add(grid);
            derecha.Controls.Add(paginador);
            derecha.Controls.Add(filtros);

            var cuerpo = new Panel { Dock = DockStyle.Fill, Padding = new Padding(24, 0, 24, 24) };
            cuerpo.Controls.Add(derecha);
            cuerpo.Controls.Add(new Panel { Dock = DockStyle.Left, Width = 16 });
            cuerpo.Controls.Add(izquierda);
            Controls.Add(cuerpo);
            Controls.Add(Tema.Encabezado("Usuarios", "Administradores y pacientes: roles y activación"));

            grid.CellClick += (s, e) => { if (e.RowIndex >= 0) Seleccionar(); };
            txtBuscar.TextChanged += (s, e) => Cargar();
            Load += (s, e) => Cargar();
        }

        private void Cargar()
        {
            try
            {
                paginador.Cargar(_usuarios.Listar(txtBuscar.Text));
                Limpiar();
            }
            catch (Exception ex) { Tema.MostrarError(this, ex); }
        }

        private void Seleccionar()
        {
            _actual = paginador.Seleccionado;
            if (_actual == null) return;
            errores.Clear();
            lblModo.Text = "Editando: " + _actual.Nombre;
            txtNombre.Text = _actual.Nombre;
            txtCorreo.Text = _actual.Correo;
            txtContrasena.Clear();
            lblAyuda.Text = "Deje la contraseña vacía para conservar la actual.";
            cboRol.SelectedItem = _actual.Rol;
            chkActivo.Checked = _actual.Estado;
            btnEstado.Enabled = true;
            btnEstado.Text = _actual.Estado ? "⏸ Desactivar" : "▶ Activar";
            btnEstado.Tag = _actual.Estado ? Tema.Advertencia : Tema.Exito;
            btnEstado.BackColor = (Color)btnEstado.Tag;
        }

        private void Limpiar()
        {
            _actual = null;
            errores.Clear();
            lblModo.Text = "Nuevo usuario";
            txtNombre.Clear();
            txtCorreo.Clear();
            txtContrasena.Clear();
            lblAyuda.Text = "Mínimo 6 caracteres, con letras y números.";
            cboRol.SelectedItem = Roles.Cliente;
            chkActivo.Checked = true;
            btnEstado.Text = "Desactivar";
            btnEstado.Enabled = false;
            grid.ClearSelection();
        }

        private void Guardar(object sender, EventArgs e)
        {
            errores.Clear();
            bool ok = true;
            if (txtNombre.Text.Trim().Length < 3) { errores.SetError(txtNombre, "Mínimo 3 caracteres"); ok = false; }
            if (!Seguridad.CorreoValido(txtCorreo.Text)) { errores.SetError(txtCorreo, "Correo no válido"); ok = false; }
            if (_actual == null && string.IsNullOrEmpty(txtContrasena.Text)) { errores.SetError(txtContrasena, "Obligatoria para usuarios nuevos"); ok = false; }
            if (cboRol.SelectedItem == null) { errores.SetError(cboRol, "Seleccione un rol"); ok = false; }
            if (!ok) return;

            var u = new Usuario
            {
                IdUsuario = _actual?.IdUsuario ?? 0,
                Nombre = txtNombre.Text,
                Correo = txtCorreo.Text,
                Rol = cboRol.SelectedItem.ToString(),
                Estado = chkActivo.Checked
            };
            try
            {
                bool nuevo = u.IdUsuario == 0;
                _usuarios.Guardar(u, txtContrasena.Text);
                Tema.Exito_(this, nuevo ? "Usuario creado." : "Usuario actualizado.");
                Cargar();
            }
            catch (Exception ex) { Tema.MostrarError(this, ex); }
        }

        private void CambiarEstado(object sender, EventArgs e)
        {
            if (_actual == null) return;
            bool activar = !_actual.Estado;
            if (!Tema.Confirmar(this, (activar ? "¿Activar" : "¿Desactivar") + " al usuario " + _actual.Nombre + "?")) return;
            try
            {
                _usuarios.CambiarEstado(_actual.IdUsuario, activar);
                Cargar();
            }
            catch (Exception ex) { Tema.MostrarError(this, ex); }
        }
    }
}
