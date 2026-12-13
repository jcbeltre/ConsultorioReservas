using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Consultorio.Entidades;
using Consultorio.Negocio;

namespace Consultorio.Presentacion.Formularios
{
    /// <summary>Pantalla de bienvenida con indicadores rápidos y próximas citas.</summary>
    public class FrmInicio : Form
    {
        public FrmInicio()
        {
            Tema.AplicarFormulario(this);
            var u = SesionActiva.Instancia.Usuario;

            var cuerpo = new Panel { Dock = DockStyle.Fill, Padding = new Padding(24, 0, 24, 24) };
            var kpis = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 120, WrapContents = false };
            var tarjeta = Tema.CrearTarjeta();
            var titulo = new Label { Text = "Próximas citas confirmadas", Font = Tema.Subtitulo, ForeColor = Tema.Texto, Dock = DockStyle.Top, Height = 34 };

            var grid = Tema.Grid();
            Tema.Columna(grid, "IdReserva", "#", 30);
            if (SesionActiva.Instancia.EsAdministrador) Tema.Columna(grid, "Usuario", "Paciente", 130);
            Tema.Columna(grid, "Servicio", "Servicio", 120);
            Tema.Columna(grid, "FechaHora", "Fecha", 70, Tema.FormatoFecha);
            Tema.Columna(grid, "FechaHora", "Hora", 60, Tema.FormatoHora).Name = "Hora";
            Tema.Columna(grid, "Duracion", "Min.", 40, null, DataGridViewContentAlignment.MiddleCenter);
            Tema.Columna(grid, "Precio", "Precio", 70, Tema.FormatoMoneda, DataGridViewContentAlignment.MiddleRight);

            tarjeta.Controls.Add(grid);
            tarjeta.Controls.Add(titulo);
            cuerpo.Controls.Add(tarjeta);
            cuerpo.Controls.Add(kpis);

            Controls.Add(cuerpo);
            Controls.Add(Tema.Encabezado("Hola, " + u.Nombre.Split(' ')[0] + " 👋",
                SesionActiva.Instancia.EsAdministrador ? "Resumen general del consultorio" : "Resumen de sus citas"));

            Load += (s, e) =>
            {
                try
                {
                    var todas = new ReservaService().Listar();
                    var proximas = todas.Where(r => r.Estado == EstadosReserva.Confirmada && r.FechaHora >= DateTime.Now)
                                        .OrderBy(r => r.FechaHora).ToList();
                    kpis.Controls.Add(Kpi("Próximas citas", proximas.Count.ToString(), Tema.Info));
                    kpis.Controls.Add(Kpi("Citas hoy", proximas.Count(r => r.FechaHora.Date == DateTime.Today).ToString(), Tema.Primario));
                    kpis.Controls.Add(Kpi("Completadas", todas.Count(r => r.Estado == EstadosReserva.Completada).ToString(), Tema.Exito));
                    kpis.Controls.Add(Kpi("Canceladas", todas.Count(r => r.Estado == EstadosReserva.Cancelada).ToString(), Tema.Peligro));
                    grid.DataSource = proximas.Take(15).ToList();
                }
                catch (Exception ex) { Tema.MostrarError(this, ex); }
            };
        }

        internal static Panel Kpi(string titulo, string valor, Color color, int ancho = 220)
        {
            var p = Tema.CrearTarjeta(DockStyle.None);
            p.Size = new Size(ancho, 100);
            p.Margin = new Padding(0, 0, 16, 0);
            p.Paint += (s, e) => { using (var b = new SolidBrush(color)) e.Graphics.FillRectangle(b, 0, 0, 5, p.Height); };
            p.Controls.Add(new Label { Text = titulo, ForeColor = Tema.TextoSuave, Font = Tema.Negrita, AutoSize = true, Location = new Point(18, 14) });
            p.Controls.Add(new Label { Text = valor, ForeColor = color, Font = Tema.Kpi, AutoSize = true, Location = new Point(16, 40) });
            return p;
        }
    }
}
