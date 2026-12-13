using System;
using System.Drawing;
using System.Windows.Forms;
using Consultorio.Entidades;
using Consultorio.Negocio;

namespace Consultorio.Presentacion.Formularios
{
    /// <summary>CRUD de servicios médicos (solo Administrador).</summary>
    public class FrmServicios : Form
    {
        private readonly ServicioService _servicios = new ServicioService();
        private readonly TextBox txtNombre, txtDescripcion, txtBuscar;
        private readonly NumericUpDown numPrecio, numDuracion;
        private readonly CheckBox chkActivo;
        private readonly Label lblModo;
        private readonly Button btnEstado, btnEliminar;
        private readonly DataGridView grid;
        private readonly Paginador<Servicio> paginador;
        private readonly ErrorProvider errores = new ErrorProvider { BlinkStyle = ErrorBlinkStyle.NeverBlink };
        private Servicio _actual;

        public FrmServicios()
        {
            Tema.AplicarFormulario(this);
            Seguridad.ExigirAdministrador();   // control de acceso por rol

            var izquierda = Tema.CrearTarjeta(DockStyle.Left);
            izquierda.Width = 330;
            var col = Tema.ColumnaCampos();
            izquierda.Controls.Add(col);

            lblModo = new Label { Text = "Nuevo servicio", Font = Tema.Subtitulo, ForeColor = Tema.Primario, AutoSize = true };
            col.Controls.Add(lblModo);
            txtNombre = Tema.Campo(col, "Nombre *", Tema.Texto_(100), 290);
            txtDescripcion = Tema.Campo(col, "Descripción", Tema.Texto_(250), 290);
            txtDescripcion.Multiline = true;
            txtDescripcion.Height = 64;
            numPrecio = Tema.Campo(col, "Precio (RD$) *", new NumericUpDown { Maximum = 999999, DecimalPlaces = 2, ThousandsSeparator = true, Increment = 100 }, 290);
            numDuracion = Tema.Campo(col, "Duración (minutos) *", new NumericUpDown { Minimum = 5, Maximum = 480, Increment = 15, Value = 30 }, 290);
            chkActivo = new CheckBox { Text = "Servicio activo (disponible para reservar)", Checked = true, AutoSize = true, Margin = new Padding(0, 10, 0, 14) };
            col.Controls.Add(chkActivo);

            col.Controls.Add(Tema.Boton("💾 Guardar", Tema.Primario, Guardar, 290));
            btnEstado = Tema.Boton("Desactivar", Tema.Advertencia, CambiarEstado, 290);
            btnEliminar = Tema.Boton("🗑 Eliminar", Tema.Peligro, Eliminar, 290);
            col.Controls.Add(btnEstado);
            col.Controls.Add(btnEliminar);
            col.Controls.Add(Tema.BotonSecundario("Nuevo / Limpiar", (s, e) => Limpiar(), 290));

            var derecha = Tema.CrearTarjeta();
            var filtros = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 48 };
            filtros.Controls.Add(new Label { Text = "Buscar:", AutoSize = true, Margin = new Padding(0, 8, 6, 0), ForeColor = Tema.TextoSuave });
            txtBuscar = new TextBox { Width = 260, BorderStyle = BorderStyle.FixedSingle, Margin = new Padding(0, 4, 0, 0) };
            filtros.Controls.Add(txtBuscar);

            grid = Tema.Grid();
            Tema.Columna(grid, "IdServicio", "#", 30, null, DataGridViewContentAlignment.MiddleCenter);
            Tema.Columna(grid, "Nombre", "Nombre", 110);
            Tema.Columna(grid, "Descripcion", "Descripción", 180);
            Tema.Columna(grid, "Precio", "Precio", 70, Tema.FormatoMoneda, DataGridViewContentAlignment.MiddleRight);
            Tema.Columna(grid, "Duracion", "Duración (min)", 60, null, DataGridViewContentAlignment.MiddleCenter);
            Tema.Columna(grid, "EstadoTexto", "Estado", 55);
            Tema.ColorearEstados(grid, "EstadoTexto");
            paginador = new Paginador<Servicio>(grid);

            derecha.Controls.Add(grid);
            derecha.Controls.Add(paginador);
            derecha.Controls.Add(filtros);

            var cuerpo = new Panel { Dock = DockStyle.Fill, Padding = new Padding(24, 0, 24, 24) };
            cuerpo.Controls.Add(derecha);
            cuerpo.Controls.Add(new Panel { Dock = DockStyle.Left, Width = 16 });
            cuerpo.Controls.Add(izquierda);
            Controls.Add(cuerpo);
            Controls.Add(Tema.Encabezado("Servicios", "Catálogo de servicios del consultorio: precio, duración y disponibilidad"));

            grid.CellClick += (s, e) => { if (e.RowIndex >= 0) Seleccionar(); };
            txtBuscar.TextChanged += (s, e) => Cargar();
            Load += (s, e) => Cargar();
        }

        private void Cargar()
        {
            try
            {
                paginador.Cargar(_servicios.Listar(txtBuscar.Text));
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
            txtDescripcion.Text = _actual.Descripcion;
            numPrecio.Value = _actual.Precio;
            numDuracion.Value = Math.Max(numDuracion.Minimum, Math.Min(numDuracion.Maximum, _actual.Duracion));
            chkActivo.Checked = _actual.Estado;
            btnEstado.Enabled = btnEliminar.Enabled = true;
            btnEstado.Text = _actual.Estado ? "⏸ Desactivar" : "▶ Activar";
            btnEstado.Tag = _actual.Estado ? Tema.Advertencia : Tema.Exito;
            btnEstado.BackColor = (Color)btnEstado.Tag;
        }

        private void Limpiar()
        {
            _actual = null;
            errores.Clear();
            lblModo.Text = "Nuevo servicio";
            txtNombre.Clear();
            txtDescripcion.Clear();
            numPrecio.Value = 0;
            numDuracion.Value = 30;
            chkActivo.Checked = true;
            btnEstado.Text = "Desactivar";
            btnEstado.Enabled = btnEliminar.Enabled = false;
            grid.ClearSelection();
        }

        private void Guardar(object sender, EventArgs e)
        {
            errores.Clear();
            if (string.IsNullOrWhiteSpace(txtNombre.Text)) { errores.SetError(txtNombre, "Obligatorio"); txtNombre.Focus(); return; }

            var s = new Servicio
            {
                IdServicio = _actual?.IdServicio ?? 0,
                Nombre = txtNombre.Text,
                Descripcion = txtDescripcion.Text,
                Precio = numPrecio.Value,
                Duracion = (int)numDuracion.Value,
                Estado = chkActivo.Checked
            };
            try
            {
                bool nuevo = s.IdServicio == 0;
                _servicios.Guardar(s);
                Tema.Exito_(this, nuevo ? "Servicio creado." : "Servicio actualizado.");
                Cargar();
            }
            catch (Exception ex) { Tema.MostrarError(this, ex); }
        }

        private void CambiarEstado(object sender, EventArgs e)
        {
            if (_actual == null) return;
            bool activar = !_actual.Estado;
            if (!Tema.Confirmar(this, (activar ? "¿Activar" : "¿Desactivar") + " el servicio \"" + _actual.Nombre + "\"?" +
                (activar ? "" : "\nNo aparecerá para nuevas reservas."))) return;
            try
            {
                _servicios.CambiarEstado(_actual, activar);
                Cargar();
            }
            catch (Exception ex) { Tema.MostrarError(this, ex); }
        }

        private void Eliminar(object sender, EventArgs e)
        {
            if (_actual == null) return;
            if (!Tema.Confirmar(this, "¿Eliminar definitivamente el servicio \"" + _actual.Nombre + "\"?")) return;
            try
            {
                _servicios.Eliminar(_actual.IdServicio);
                Cargar();
            }
            catch (Exception ex) { Tema.MostrarError(this, ex); }
        }
    }
}
