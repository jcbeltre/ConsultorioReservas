using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Consultorio.Entidades;
using Consultorio.Negocio;

namespace Consultorio.Presentacion.Formularios
{
    /// <summary>
    /// Formulario operativo: crear, verificar disponibilidad, reprogramar, cancelar y completar reservas.
    /// Toda la lógica vive en ReservaService; aquí solo se capturan datos y se muestran resultados.
    /// </summary>
    public class FrmReservas : Form
    {
        private readonly ReservaService _reservas = new ReservaService();
        private readonly bool _admin = SesionActiva.Instancia.EsAdministrador;

        private readonly ComboBox cboPaciente, cboServicio, cboHora, cboEstadoFiltro;
        private readonly DateTimePicker dtpFecha;
        private readonly Label lblModo, lblResumen, lblDisponibilidad, lblCorreo;
        private readonly TextBox txtBuscar;
        private readonly Button btnVerificar, btnReservar, btnReprogramar, btnCancelar, btnCompletar;
        private readonly DataGridView grid;
        private readonly Paginador<Reserva> paginador;
        private readonly ErrorProvider errores = new ErrorProvider { BlinkStyle = ErrorBlinkStyle.NeverBlink };
        private readonly Timer temporizadorBusqueda = new Timer { Interval = 350 };

        private Reserva _seleccionada;   // != null => modo edición (reprogramar/cancelar)

        public FrmReservas()
        {
            Tema.AplicarFormulario(this);

            // ===================== Panel izquierdo: datos de la reserva =====================
            var izquierda = Tema.CrearTarjeta(DockStyle.Left);
            izquierda.Width = 330;
            var col = Tema.ColumnaCampos();
            izquierda.Controls.Add(col);

            lblModo = new Label { Text = "Nueva reserva", Font = Tema.Subtitulo, ForeColor = Tema.Primario, AutoSize = true, Margin = new Padding(0, 0, 0, 4) };
            col.Controls.Add(lblModo);

            cboPaciente = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            if (_admin) Tema.Campo(col, "Paciente", cboPaciente, 290);
            else
            {
                col.Controls.Add(Tema.Etiqueta("Paciente"));
                col.Controls.Add(new Label { Text = SesionActiva.Instancia.Usuario.Nombre, AutoSize = true, Font = Tema.Normal, ForeColor = Tema.Texto });
            }

            cboServicio = Tema.Campo(col, "Servicio (solo activos)", new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList }, 290);
            dtpFecha = Tema.Campo(col, "Fecha", new DateTimePicker { Format = DateTimePickerFormat.Long, MinDate = DateTime.Today }, 290);
            cboHora = Tema.Campo(col, "Hora de inicio", new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList }, 290);

            lblResumen = new Label { AutoSize = false, Width = 290, Height = 66, ForeColor = Tema.Texto, BackColor = Tema.Fondo, Padding = new Padding(8), Margin = new Padding(0, 10, 0, 6) };
            col.Controls.Add(lblResumen);
            lblDisponibilidad = new Label { AutoSize = false, Width = 290, Height = 54, Font = Tema.Negrita, Margin = new Padding(0, 0, 0, 8) };
            col.Controls.Add(lblDisponibilidad);

            btnVerificar = Tema.Boton("🔍 Verificar disponibilidad", Tema.Info, (s, e) => Verificar(true), 290);
            btnReservar = Tema.Boton("✔ Confirmar reserva", Tema.Primario, Reservar, 290);
            btnReprogramar = Tema.Boton("↻ Reprogramar", Tema.Advertencia, Reprogramar, 141);
            btnCancelar = Tema.Boton("✖ Cancelar cita", Tema.Peligro, Cancelar, 141);
            btnCompletar = Tema.Boton("☑ Marcar completada", Tema.Exito, Completar, 290);
            var btnLimpiar = Tema.BotonSecundario("Nueva / Limpiar", (s, e) => Limpiar(), 290);

            col.Controls.Add(btnVerificar);
            col.Controls.Add(btnReservar);
            var fila = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0), WrapContents = false };
            fila.Controls.Add(btnReprogramar);
            fila.Controls.Add(btnCancelar);
            col.Controls.Add(fila);
            if (_admin) col.Controls.Add(btnCompletar);
            col.Controls.Add(btnLimpiar);

            lblCorreo = new Label { AutoSize = false, Width = 290, Height = 40, Font = Tema.Pequena, ForeColor = Tema.TextoSuave };
            col.Controls.Add(lblCorreo);

            // ===================== Panel derecho: listado =====================
            var derecha = Tema.CrearTarjeta();
            var filtros = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 48, WrapContents = false };
            filtros.Controls.Add(new Label { Text = "Buscar:", AutoSize = true, Margin = new Padding(0, 8, 6, 0), ForeColor = Tema.TextoSuave });
            txtBuscar = new TextBox { Width = 230, BorderStyle = BorderStyle.FixedSingle, Margin = new Padding(0, 4, 16, 0) };
            filtros.Controls.Add(txtBuscar);
            filtros.Controls.Add(new Label { Text = "Estado:", AutoSize = true, Margin = new Padding(0, 8, 6, 0), ForeColor = Tema.TextoSuave });
            cboEstadoFiltro = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 140, Margin = new Padding(0, 4, 16, 0) };
            cboEstadoFiltro.Items.Add("(Todos)");
            cboEstadoFiltro.Items.AddRange(EstadosReserva.Todos);
            cboEstadoFiltro.SelectedIndex = 1;   // por defecto: Confirmadas
            filtros.Controls.Add(cboEstadoFiltro);
            filtros.Controls.Add(Tema.BotonSecundario("↻ Actualizar", (s, e) => CargarReservas(), 120));

            grid = Tema.Grid();
            Tema.Columna(grid, "IdReserva", "#", 35, null, DataGridViewContentAlignment.MiddleCenter);
            if (_admin) Tema.Columna(grid, "Usuario", "Paciente", 130);
            Tema.Columna(grid, "Servicio", "Servicio", 120);
            Tema.Columna(grid, "FechaHora", "Fecha", 80, "ddd dd/MM/yyyy");
            Tema.Columna(grid, "FechaHora", "Inicio", 65, Tema.FormatoHora).Name = "Inicio";
            Tema.Columna(grid, "FechaHoraFin", "Fin", 65, Tema.FormatoHora);
            Tema.Columna(grid, "Duracion", "Min.", 40, null, DataGridViewContentAlignment.MiddleCenter);
            Tema.Columna(grid, "Precio", "Precio", 75, Tema.FormatoMoneda, DataGridViewContentAlignment.MiddleRight);
            Tema.Columna(grid, "Estado", "Estado", 75);
            Tema.ColorearEstados(grid, "Estado");
            paginador = new Paginador<Reserva>(grid) { TamanoPagina = 14 };

            derecha.Controls.Add(grid);
            derecha.Controls.Add(paginador);
            derecha.Controls.Add(filtros);

            var cuerpo = new Panel { Dock = DockStyle.Fill, Padding = new Padding(24, 0, 24, 24) };
            var separador = new Panel { Dock = DockStyle.Left, Width = 16 };
            cuerpo.Controls.Add(derecha);
            cuerpo.Controls.Add(separador);
            cuerpo.Controls.Add(izquierda);

            Controls.Add(cuerpo);
            Controls.Add(Tema.Encabezado("Reservas",
                _admin ? "Gestione las citas de todos los pacientes" : "Agende, reprograme o cancele sus citas"));

            // ===================== Eventos =====================
            cboServicio.SelectedIndexChanged += (s, e) => ActualizarResumen();
            dtpFecha.ValueChanged += (s, e) => ActualizarResumen();
            cboHora.SelectedIndexChanged += (s, e) => ActualizarResumen();
            cboPaciente.SelectedIndexChanged += (s, e) => ActualizarResumen();
            grid.SelectionChanged += (s, e) => Seleccionar();
            cboEstadoFiltro.SelectedIndexChanged += (s, e) => CargarReservas();
            txtBuscar.TextChanged += (s, e) => { temporizadorBusqueda.Stop(); temporizadorBusqueda.Start(); };
            temporizadorBusqueda.Tick += (s, e) => { temporizadorBusqueda.Stop(); CargarReservas(); };

            Load += (s, e) => CargarCatalogos();
        }

        // ============================== CARGA ==============================

        private void CargarCatalogos()
        {
            try
            {
                if (_admin)
                {
                    cboPaciente.DataSource = new UsuarioService().ListarClientesActivos();
                    cboPaciente.DisplayMember = "Nombre";
                }
                cboServicio.DataSource = new ServicioService().ListarActivos();

                // Horarios cada 15 minutos dentro del horario de atención
                var horas = new List<HoraItem>();
                for (var t = TimeSpan.FromHours(ReservaService.HoraApertura); t < TimeSpan.FromHours(ReservaService.HoraCierre); t = t.Add(TimeSpan.FromMinutes(15)))
                    horas.Add(new HoraItem(t));
                cboHora.DataSource = horas;

                var manana = DateTime.Today.AddDays(1);
                dtpFecha.Value = manana.DayOfWeek == DayOfWeek.Sunday ? manana.AddDays(1) : manana;
                Limpiar();
                CargarReservas();
            }
            catch (Exception ex) { Tema.MostrarError(this, ex); }
        }

        private void CargarReservas()
        {
            try
            {
                string estado = cboEstadoFiltro.SelectedIndex > 0 ? cboEstadoFiltro.SelectedItem.ToString() : null;
                paginador.Cargar(_reservas.Listar(estado, txtBuscar.Text));
                grid.ClearSelection();
                Limpiar();
            }
            catch (Exception ex) { Tema.MostrarError(this, ex); }
        }

        // ============================== SELECCIÓN ==============================

        private void Seleccionar()
        {
            if (!grid.Focused && !grid.ContainsFocus) return;   // ignorar cambios al recargar
            var r = paginador.Seleccionado;
            if (r == null) return;

            _seleccionada = r;
            bool editable = r.Estado == EstadosReserva.Confirmada;
            lblModo.Text = "Reserva #" + r.IdReserva + " (" + r.Estado + ")";
            lblModo.ForeColor = Tema.ColorEstado(r.Estado);

            // Cargar fecha/hora actual para facilitar la reprogramación
            if (r.FechaHora.Date >= dtpFecha.MinDate) dtpFecha.Value = r.FechaHora.Date;
            var hora = ((List<HoraItem>)cboHora.DataSource).FirstOrDefault(h => h.Hora == r.FechaHora.TimeOfDay);
            if (hora != null) cboHora.SelectedItem = hora;
            var serv = ((List<Servicio>)cboServicio.DataSource).FirstOrDefault(x => x.IdServicio == r.IdServicio);
            if (serv != null) cboServicio.SelectedItem = serv;
            if (_admin)
            {
                var pac = ((List<Usuario>)cboPaciente.DataSource).FirstOrDefault(x => x.IdUsuario == r.IdUsuario);
                if (pac != null) cboPaciente.SelectedItem = pac;
            }

            cboServicio.Enabled = cboPaciente.Enabled = false;   // al reprogramar solo cambia fecha/hora
            btnReservar.Enabled = false;
            btnReprogramar.Enabled = btnCancelar.Enabled = btnCompletar.Enabled = editable;
            dtpFecha.Enabled = cboHora.Enabled = btnVerificar.Enabled = editable;
            ActualizarResumen();
        }

        private void Limpiar()
        {
            _seleccionada = null;
            errores.Clear();
            lblModo.Text = "Nueva reserva";
            lblModo.ForeColor = Tema.Primario;
            cboServicio.Enabled = cboPaciente.Enabled = dtpFecha.Enabled = cboHora.Enabled = true;
            btnVerificar.Enabled = btnReservar.Enabled = true;
            btnReprogramar.Enabled = btnCancelar.Enabled = btnCompletar.Enabled = false;
            grid.ClearSelection();
            ActualizarResumen();
        }

        // ============================== CÁLCULOS EN PANTALLA ==============================

        private DateTime? InicioSeleccionado()
        {
            var h = cboHora.SelectedItem as HoraItem;
            return h == null ? (DateTime?)null : dtpFecha.Value.Date.Add(h.Hora);
        }

        private int DuracionActual()
        {
            if (_seleccionada != null) return _seleccionada.Duracion;
            var s = cboServicio.SelectedItem as Servicio;
            return s?.Duracion ?? 0;
        }

        private void ActualizarResumen()
        {
            lblDisponibilidad.Text = "";
            lblDisponibilidad.BackColor = Tema.Tarjeta;
            var inicio = InicioSeleccionado();
            var s = cboServicio.SelectedItem as Servicio;
            if (inicio == null || (s == null && _seleccionada == null)) { lblResumen.Text = "Seleccione servicio, fecha y hora."; return; }

            int duracion = DuracionActual();
            decimal precio = _seleccionada != null ? _seleccionada.Precio : s.Precio;
            var fin = ReservaService.CalcularFin(inicio.Value, duracion);
            lblResumen.Text = string.Format("🕒 {0:hh:mm tt} → {1:hh:mm tt}  ({2} min)\n💲 Precio: {3:C2}\n📆 {0:dddd dd 'de' MMMM}", inicio, fin, duracion, precio);
        }

        // ============================== ACCIONES ==============================

        /// <summary>Consulta a la BD si el rango [inicio, inicio + duración] está libre.</summary>
        private bool Verificar(bool mostrarSiLibre)
        {
            errores.Clear();
            var inicio = InicioSeleccionado();
            var servicio = cboServicio.SelectedItem as Servicio;
            if (_seleccionada == null && servicio == null) { errores.SetError(cboServicio, "Seleccione un servicio"); return false; }
            if (_admin && _seleccionada == null && cboPaciente.SelectedItem == null) { errores.SetError(cboPaciente, "Seleccione el paciente"); return false; }
            if (inicio == null) { errores.SetError(cboHora, "Seleccione la hora"); return false; }

            try
            {
                Cursor = Cursors.WaitCursor;
                int idServicio = _seleccionada?.IdServicio ?? servicio.IdServicio;
                int? idCliente = _seleccionada?.IdUsuario ?? (cboPaciente.SelectedItem as Usuario)?.IdUsuario;
                var choques = _reservas.VerificarDisponibilidad(idServicio, inicio.Value, idCliente, _seleccionada?.IdReserva);

                if (choques.Count == 0)
                {
                    if (mostrarSiLibre) MostrarDisponibilidad(true, "✔ Horario disponible");
                    return true;
                }
                var detalle = string.Join("\n", choques.Take(2).Select(c => string.Format("• {0:hh:mm tt}-{1:hh:mm tt} {2}", c.FechaHora, c.FechaHoraFin, c.Servicio)));
                MostrarDisponibilidad(false, "✖ Ocupado:\n" + detalle);
                return false;
            }
            catch (Exception ex)
            {
                MostrarDisponibilidad(false, "✖ " + ex.Message);
                return false;
            }
            finally { Cursor = Cursors.Default; }
        }

        private void MostrarDisponibilidad(bool libre, string texto)
        {
            lblDisponibilidad.Text = texto;
            lblDisponibilidad.ForeColor = libre ? Tema.Exito : Tema.Peligro;
            lblDisponibilidad.BackColor = libre ? Color.FromArgb(220, 252, 231) : Color.FromArgb(254, 226, 226);
            lblDisponibilidad.Padding = new Padding(6);
        }

        private async void Reservar(object sender, EventArgs e)
        {
            if (!Verificar(false)) return;
            var servicio = (Servicio)cboServicio.SelectedItem;
            var inicio = InicioSeleccionado().Value;
            if (!Tema.Confirmar(this, string.Format("¿Confirmar la reserva de {0} para el {1:dddd dd/MM/yyyy} a las {1:hh:mm tt}?", servicio.Nombre, inicio))) return;

            try
            {
                var r = _reservas.Crear(servicio.IdServicio, inicio, (cboPaciente.SelectedItem as Usuario)?.IdUsuario);
                Tema.Exito_(this, "Reserva #" + r.IdReserva + " confirmada.");
                CargarReservas();
                await Notificar(r, "Confirmada");
            }
            catch (Exception ex) { Tema.MostrarError(this, ex); }
        }

        private async void Reprogramar(object sender, EventArgs e)
        {
            if (_seleccionada == null) return;
            if (!Verificar(false)) return;
            var inicio = InicioSeleccionado().Value;
            if (!Tema.Confirmar(this, string.Format("¿Reprogramar la reserva #{0} al {1:dddd dd/MM/yyyy hh:mm tt}?", _seleccionada.IdReserva, inicio))) return;

            try
            {
                var r = _reservas.Reprogramar(_seleccionada.IdReserva, inicio);
                Tema.Exito_(this, "Reserva #" + r.IdReserva + " reprogramada.");
                CargarReservas();
                await Notificar(r, "Reprogramada");
            }
            catch (Exception ex) { Tema.MostrarError(this, ex); }
        }

        private async void Cancelar(object sender, EventArgs e)
        {
            if (_seleccionada == null) return;
            if (!Tema.Confirmar(this, "¿Cancelar la reserva #" + _seleccionada.IdReserva + "? El horario quedará libre para otros pacientes.")) return;

            try
            {
                var r = _reservas.Cancelar(_seleccionada.IdReserva);
                Tema.Exito_(this, "Reserva #" + r.IdReserva + " cancelada.");
                CargarReservas();
                await Notificar(r, "Cancelada");
            }
            catch (Exception ex) { Tema.MostrarError(this, ex); }
        }

        private void Completar(object sender, EventArgs e)
        {
            if (_seleccionada == null) return;
            if (!Tema.Confirmar(this, "¿Marcar la reserva #" + _seleccionada.IdReserva + " como completada (paciente atendido)?")) return;
            try
            {
                _reservas.Completar(_seleccionada.IdReserva);
                CargarReservas();
            }
            catch (Exception ex) { Tema.MostrarError(this, ex); }
        }

        private async System.Threading.Tasks.Task Notificar(Reserva r, string accion)
        {
            lblCorreo.ForeColor = Tema.TextoSuave;
            lblCorreo.Text = "✉ Enviando correo a " + r.Correo + "...";
            var error = await _reservas.NotificarAsync(r, accion);
            if (IsDisposed) return;
            lblCorreo.ForeColor = error == null ? Tema.Exito : Tema.Advertencia;
            lblCorreo.Text = error == null ? "✉ Correo enviado a " + r.Correo : "⚠ " + error;
        }

        private class HoraItem
        {
            public TimeSpan Hora { get; }
            public HoraItem(TimeSpan hora) { Hora = hora; }
            public override string ToString() => DateTime.Today.Add(Hora).ToString("hh:mm tt");
        }
    }
}
