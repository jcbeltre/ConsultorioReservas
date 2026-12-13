using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;
using Consultorio.Entidades;
using Consultorio.Negocio;

namespace Consultorio.Presentacion.Formularios
{
    /// <summary>Reportes de uso y cancelaciones (sp_ReporteReservas) con indicadores y gráficos.</summary>
    public class FrmReportes : Form
    {
        private readonly ReservaService _reservas = new ReservaService();
        private readonly bool _admin = SesionActiva.Instancia.EsAdministrador;

        private readonly DateTimePicker dtpDesde, dtpHasta;
        private readonly ComboBox cboUsuario, cboEstado;
        private readonly FlowLayoutPanel kpis;
        private readonly DataGridView grid;
        private readonly Paginador<Reserva> paginador;
        private readonly Chart chartServicios, chartEstados;

        public FrmReportes()
        {
            SuspendLayout();
            Tema.AplicarFormulario(this);

            // ---------------- Filtros ----------------
            var filtros = Tema.CrearTarjeta(DockStyle.Top);
            filtros.Height = 64;
            filtros.Padding = new Padding(14, 12, 14, 8);
            var fl = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, BackColor = Tema.Tarjeta };
            filtros.Controls.Add(fl);

            dtpDesde = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 120, Value = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-1) };
            dtpHasta = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 120, Value = DateTime.Today.AddMonths(1) };
            cboUsuario = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 210 };
            cboEstado = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 130 };
            cboEstado.Items.Add("(Todos)");
            cboEstado.Items.AddRange(EstadosReserva.Todos);
            cboEstado.SelectedIndex = 0;

            Filtro(fl, "Desde:", dtpDesde);
            Filtro(fl, "Hasta:", dtpHasta);
            if (_admin) Filtro(fl, "Paciente:", cboUsuario);
            Filtro(fl, "Estado:", cboEstado);
            var btn = Tema.Boton("📊 Generar", Tema.Primario, (s, e) => Generar(), 120);
            btn.Margin = new Padding(6, 0, 0, 0);
            fl.Controls.Add(btn);

            // ---------------- Indicadores ----------------
            kpis = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 116, WrapContents = false, Padding = new Padding(0, 14, 0, 0) };

            // ---------------- Grid + gráficos ----------------
            var tabla = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, Padding = new Padding(0) };
            tabla.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
            tabla.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
            tabla.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
            tabla.RowStyles.Add(new RowStyle(SizeType.Percent, 45));

            var tarjetaGrid = Tema.CrearTarjeta();
            tarjetaGrid.Margin = new Padding(0, 0, 12, 0);
            grid = Tema.Grid();
            Tema.Columna(grid, "IdReserva", "#", 30, null, DataGridViewContentAlignment.MiddleCenter);
            if (_admin) Tema.Columna(grid, "Usuario", "Paciente", 120);
            Tema.Columna(grid, "Servicio", "Servicio", 110);
            Tema.Columna(grid, "FechaHora", "Fecha y hora", 105, "dd/MM/yyyy hh:mm tt");
            Tema.Columna(grid, "Duracion", "Min.", 35, null, DataGridViewContentAlignment.MiddleCenter);
            Tema.Columna(grid, "Precio", "Precio", 70, Tema.FormatoMoneda, DataGridViewContentAlignment.MiddleRight);
            Tema.Columna(grid, "Estado", "Estado", 70);
            Tema.ColorearEstados(grid, "Estado");
            paginador = new Paginador<Reserva>(grid) { TamanoPagina = 15 };
            tarjetaGrid.Controls.Add(grid);
            tarjetaGrid.Controls.Add(paginador);
            tarjetaGrid.Controls.Add(new Label { Text = "Detalle de reservas", Font = Tema.Subtitulo, Dock = DockStyle.Top, Height = 32, ForeColor = Tema.Texto });
            tabla.Controls.Add(tarjetaGrid, 0, 0);
            tabla.SetRowSpan(tarjetaGrid, 2);

            chartServicios = CrearGrafico("Reservas por servicio");
            chartEstados = CrearGrafico("Confirmadas vs. completadas vs. canceladas");
            var t1 = Tema.CrearTarjeta(); t1.MinimumSize = new Size(150, 150); t1.Padding = new Padding(6); t1.Margin = new Padding(0, 0, 0, 12); t1.Controls.Add(chartServicios);
            var t2 = Tema.CrearTarjeta(); t2.MinimumSize = new Size(150, 150); t2.Padding = new Padding(6); t2.Margin = new Padding(0); t2.Controls.Add(chartEstados);
            tabla.Controls.Add(t1, 1, 0);
            tabla.Controls.Add(t2, 1, 1);

            var cuerpo = new Panel { Dock = DockStyle.Fill, Padding = new Padding(24, 0, 24, 24) };
            var espacio = new Panel { Dock = DockStyle.Top, Height = 14 };
            cuerpo.Controls.Add(tabla);
            cuerpo.Controls.Add(espacio);
            cuerpo.Controls.Add(kpis);
            cuerpo.Controls.Add(filtros);

            Controls.Add(cuerpo);
            Controls.Add(Tema.Encabezado(_admin ? "Reportes" : "Mi historial",
                _admin ? "Uso de servicios, cancelaciones e ingresos estimados" : "Historial de sus citas"));

            ResumeLayout(false);
            Load += (s, e) => CargarFiltros();
        }

        private static void Filtro(FlowLayoutPanel fl, string texto, Control c)
        {
            fl.Controls.Add(new Label { Text = texto, AutoSize = true, ForeColor = Tema.TextoSuave, Font = Tema.Negrita, Margin = new Padding(6, 9, 4, 0) });
            c.Margin = new Padding(0, 5, 10, 0);
            fl.Controls.Add(c);
        }

        private void CargarFiltros()
        {
            try
            {
                if (_admin)
                {
                    var lista = new List<Usuario> { new Usuario { IdUsuario = 0, Nombre = "(Todos)" } };
                    lista.AddRange(new UsuarioService().Listar());
                    cboUsuario.DataSource = lista;
                    cboUsuario.DisplayMember = "Nombre";
                }
                Generar();
            }
            catch (Exception ex) { Tema.MostrarError(this, ex); }
        }

        private void Generar()
        {
            try
            {
                Cursor = Cursors.WaitCursor;
                var u = cboUsuario.SelectedItem as Usuario;
                int? idUsuario = u == null || u.IdUsuario == 0 ? (int?)null : u.IdUsuario;
                string estado = cboEstado.SelectedIndex > 0 ? cboEstado.SelectedItem.ToString() : null;

                var r = _reservas.Reporte(dtpDesde.Value, dtpHasta.Value, idUsuario, estado);
                paginador.Cargar(r.Detalle);
                MostrarIndicadores(r);
                MostrarGraficos(r);
            }
            catch (Exception ex) { Tema.MostrarError(this, ex); }
            finally { Cursor = Cursors.Default; }
        }

        private void MostrarIndicadores(ResumenReporte r)
        {
            kpis.SuspendLayout();
            kpis.Controls.Clear();
            kpis.Controls.Add(FrmInicio.Kpi("Total de reservas", r.Total.ToString(), Tema.PrimarioOscuro, 190));
            kpis.Controls.Add(FrmInicio.Kpi("Confirmadas", r.Confirmadas.ToString(), Tema.Info, 170));
            kpis.Controls.Add(FrmInicio.Kpi("Completadas", r.Completadas.ToString(), Tema.Exito, 170));
            kpis.Controls.Add(FrmInicio.Kpi("Canceladas", r.Canceladas + "  (" + r.PorcentajeCancelacion.ToString("0.#") + "%)", Tema.Peligro, 200));
            kpis.Controls.Add(FrmInicio.Kpi("Ingresos estimados", r.IngresosEstimados.ToString("C2"), Tema.Advertencia, 250));
            kpis.ResumeLayout();
        }

        // ---------------------------- Gráficos ----------------------------

        private static Chart CrearGrafico(string titulo)
        {
            // MinimumSize evita "Height must be greater than 0px" mientras se acomoda el diseño
            var c = new Chart { Dock = DockStyle.Fill, BackColor = Tema.Tarjeta, MinimumSize = new Size(120, 120) };
            var area = new ChartArea("principal") { BackColor = Tema.Tarjeta };
            area.AxisX.MajorGrid.Enabled = false;
            area.AxisY.MajorGrid.LineColor = Tema.Borde;
            area.AxisX.LabelStyle.Font = Tema.Pequena;
            area.AxisY.LabelStyle.Font = Tema.Pequena;
            area.AxisX.Interval = 1;
            area.AxisY.Interval = 1;
            c.ChartAreas.Add(area);
            c.Titles.Add(new Title(titulo, Docking.Top, Tema.Subtitulo, Tema.Texto));
            c.Legends.Add(new Legend { Docking = Docking.Bottom, Alignment = StringAlignment.Center, Font = Tema.Pequena, BackColor = Tema.Tarjeta });
            return c;
        }

        private void MostrarGraficos(ResumenReporte r)
        {
            // 1) Columnas apiladas: reservas por servicio, separadas por estado
            chartServicios.Series.Clear();
            var nombres = new[] { EstadosReserva.Confirmada, EstadosReserva.Completada, EstadosReserva.Cancelada };
            var datos = r.PorServicio();
            for (int i = 0; i < nombres.Length; i++)
            {
                var s = new Series(nombres[i]) { ChartType = SeriesChartType.StackedColumn, Color = Tema.ColorEstado(nombres[i]), IsValueShownAsLabel = false };
                foreach (var d in datos) s.Points.AddXY(d.Key, d.Value[i]);
                chartServicios.Series.Add(s);
            }
            int max = datos.Count == 0 ? 1 : datos.Max(d => d.Value.Sum());
            chartServicios.ChartAreas[0].AxisY.Interval = Math.Max(1, Math.Ceiling(max / 6.0));

            // 2) Dona: proporción por estado
            chartEstados.Series.Clear();
            var dona = new Series("Estados") { ChartType = SeriesChartType.Doughnut, IsValueShownAsLabel = true, Font = Tema.Negrita, LabelForeColor = Color.White };
            dona["PieLabelStyle"] = "Inside";
            dona["DoughnutRadius"] = "55";
            AgregarPunto(dona, EstadosReserva.Confirmada, r.Confirmadas);
            AgregarPunto(dona, EstadosReserva.Completada, r.Completadas);
            AgregarPunto(dona, EstadosReserva.Cancelada, r.Canceladas);
            chartEstados.Series.Add(dona);
        }

        private static void AgregarPunto(Series s, string estado, int valor)
        {
            if (valor <= 0) return;
            int i = s.Points.AddXY(estado, valor);
            s.Points[i].Color = Tema.ColorEstado(estado);
            s.Points[i].LegendText = estado + " (" + valor + ")";
        }
    }
}
