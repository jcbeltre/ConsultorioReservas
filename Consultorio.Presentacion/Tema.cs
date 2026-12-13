using System;
using System.Drawing;
using System.Windows.Forms;
using Consultorio.Entidades;
using Consultorio.Negocio;

namespace Consultorio.Presentacion
{
    /// <summary>Paleta de colores, fuentes y fábricas de controles para un diseño uniforme.</summary>
    internal static class Tema
    {
        // ---------- Paleta ----------
        public static readonly Color Primario = Color.FromArgb(13, 148, 136);
        public static readonly Color PrimarioOscuro = Color.FromArgb(17, 78, 74);
        public static readonly Color PrimarioClaro = Color.FromArgb(204, 251, 241);
        public static readonly Color Fondo = Color.FromArgb(243, 246, 248);
        public static readonly Color Tarjeta = Color.White;
        public static readonly Color Borde = Color.FromArgb(226, 232, 240);
        public static readonly Color Texto = Color.FromArgb(30, 41, 59);
        public static readonly Color TextoSuave = Color.FromArgb(100, 116, 139);
        public static readonly Color Exito = Color.FromArgb(22, 163, 74);
        public static readonly Color Peligro = Color.FromArgb(220, 38, 38);
        public static readonly Color Advertencia = Color.FromArgb(217, 119, 6);
        public static readonly Color Info = Color.FromArgb(37, 99, 235);
        public static readonly Color Neutro = Color.FromArgb(100, 116, 139);
        public static readonly Color Deshabilitado = Color.FromArgb(203, 213, 225);

        // ---------- Fuentes ----------
        public static readonly Font Normal = new Font("Segoe UI", 9.75f);
        public static readonly Font Negrita = new Font("Segoe UI Semibold", 9.75f);
        public static readonly Font Titulo = new Font("Segoe UI Semibold", 17f);
        public static readonly Font Subtitulo = new Font("Segoe UI Semibold", 11.5f);
        public static readonly Font Pequena = new Font("Segoe UI", 8.5f);
        public static readonly Font Kpi = new Font("Segoe UI Semibold", 20f);

        public const string FormatoMoneda = "C2";
        public const string FormatoFecha = "dd/MM/yyyy";
        public const string FormatoHora = "hh:mm tt";

        public static void AplicarFormulario(Form f)
        {
            f.BackColor = Fondo;
            f.Font = Normal;
            f.ForeColor = Texto;
        }

        // ---------- Botones con estados claros (normal / hover / deshabilitado) ----------
        public static Button Boton(string texto, Color color, EventHandler click = null, int ancho = 140)
        {
            var b = new Button
            {
                Text = texto,
                Width = ancho,
                Height = 36,
                FlatStyle = FlatStyle.Flat,
                BackColor = color,
                ForeColor = Color.White,
                Font = Negrita,
                Cursor = Cursors.Hand,
                Margin = new Padding(0, 0, 8, 8),
                Tag = color
            };
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = ControlPaint.Dark(color, 0.08f);
            b.FlatAppearance.MouseDownBackColor = ControlPaint.Dark(color, 0.2f);
            b.EnabledChanged += (s, e) =>
            {
                b.BackColor = b.Enabled ? (Color)b.Tag : Deshabilitado;
                b.Cursor = b.Enabled ? Cursors.Hand : Cursors.Default;
            };
            if (click != null) b.Click += click;
            return b;
        }

        public static Button BotonSecundario(string texto, EventHandler click = null, int ancho = 140)
        {
            var b = Boton(texto, Color.White, click, ancho);
            b.ForeColor = Texto;
            b.FlatAppearance.BorderSize = 1;
            b.FlatAppearance.BorderColor = Borde;
            b.FlatAppearance.MouseOverBackColor = Fondo;
            return b;
        }

        // ---------- Etiquetas y paneles ----------
        public static Label Etiqueta(string texto, Font fuente = null, Color? color = null)
        {
            return new Label
            {
                Text = texto,
                AutoSize = true,
                Font = fuente ?? Negrita,
                ForeColor = color ?? TextoSuave,
                Margin = new Padding(0, 8, 0, 3)
            };
        }

        public static Panel Encabezado(string titulo, string subtitulo)
        {
            var p = new Panel { Dock = DockStyle.Top, Height = 72, BackColor = Fondo, Padding = new Padding(24, 14, 24, 0) };
            var lt = new Label { Text = titulo, Font = Titulo, ForeColor = Texto, AutoSize = true, Location = new Point(22, 10) };
            var ls = new Label { Text = subtitulo, Font = Normal, ForeColor = TextoSuave, AutoSize = true, Location = new Point(25, 44) };
            p.Controls.Add(lt);
            p.Controls.Add(ls);
            return p;
        }

        /// <summary>Panel blanco con borde, usado como "tarjeta".</summary>
        public static Panel CrearTarjeta(DockStyle dock = DockStyle.Fill)
        {
            var p = new Panel { Dock = dock, BackColor = Tarjeta, Padding = new Padding(16) };
            p.Paint += (s, e) =>
            {
                using (var pen = new Pen(Borde))
                    e.Graphics.DrawRectangle(pen, 0, 0, p.Width - 1, p.Height - 1);
            };
            return p;
        }

        /// <summary>Columna vertical de campos (etiqueta arriba, control abajo).</summary>
        public static FlowLayoutPanel ColumnaCampos()
        {
            return new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                BackColor = Tarjeta
            };
        }

        public static T Campo<T>(FlowLayoutPanel columna, string etiqueta, T control, int ancho = 260) where T : Control
        {
            columna.Controls.Add(Etiqueta(etiqueta));
            control.Width = ancho;
            control.Font = Normal;
            control.Margin = new Padding(0, 0, 0, 4);
            columna.Controls.Add(control);
            return control;
        }

        public static TextBox Texto_(int max = 100) => new TextBox { MaxLength = max, BorderStyle = BorderStyle.FixedSingle };

        // ---------- DataGridView estilizado ----------
        public static DataGridView Grid()
        {
            var g = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                AutoGenerateColumns = false,
                MultiSelect = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                RowHeadersVisible = false,
                BackgroundColor = Tarjeta,
                BorderStyle = BorderStyle.None,
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                GridColor = Borde,
                EnableHeadersVisualStyles = false,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                ColumnHeadersHeight = 38,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                Font = Normal
            };
            g.RowTemplate.Height = 32;
            g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            g.ColumnHeadersDefaultCellStyle.BackColor = PrimarioOscuro;
            g.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            g.ColumnHeadersDefaultCellStyle.Font = Negrita;
            g.ColumnHeadersDefaultCellStyle.SelectionBackColor = PrimarioOscuro;
            g.ColumnHeadersDefaultCellStyle.Padding = new Padding(6, 0, 0, 0);
            g.DefaultCellStyle.SelectionBackColor = PrimarioClaro;
            g.DefaultCellStyle.SelectionForeColor = Texto;
            g.DefaultCellStyle.ForeColor = Texto;
            g.DefaultCellStyle.Padding = new Padding(6, 0, 0, 0);
            g.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
            return g;
        }

        public static DataGridViewTextBoxColumn Columna(DataGridView g, string propiedad, string encabezado,
            float peso = 100, string formato = null, DataGridViewContentAlignment? alineacion = null)
        {
            var c = new DataGridViewTextBoxColumn
            {
                DataPropertyName = propiedad,
                Name = propiedad,
                HeaderText = encabezado,
                FillWeight = peso,
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            if (formato != null) c.DefaultCellStyle.Format = formato;
            if (alineacion.HasValue) c.DefaultCellStyle.Alignment = alineacion.Value;
            g.Columns.Add(c);
            return c;
        }

        /// <summary>Colorea la columna "Estado" (o "EstadoTexto") según su valor.</summary>
        public static void ColorearEstados(DataGridView g, string columna)
        {
            g.CellFormatting += (s, e) =>
            {
                if (e.RowIndex < 0 || g.Columns[e.ColumnIndex].Name != columna || e.Value == null) return;
                e.CellStyle.ForeColor = ColorEstado(e.Value.ToString());
                e.CellStyle.SelectionForeColor = e.CellStyle.ForeColor;
                e.CellStyle.Font = Negrita;
            };
        }

        public static Color ColorEstado(string estado)
        {
            switch (estado)
            {
                case EstadosReserva.Confirmada: return Info;
                case EstadosReserva.Completada: return Exito;
                case EstadosReserva.Cancelada: return Peligro;
                case "Activo": return Exito;
                case "Inactivo": return Neutro;
                default: return Texto;
            }
        }

        // ---------- Mensajes ----------
        public static void MostrarError(IWin32Window owner, Exception ex)
        {
            bool controlado = ex is NegocioException;
            string msg = controlado ? ex.Message : "Ocurrió un error inesperado:\n" + ex.Message;
            MessageBox.Show(owner, msg, controlado ? "Validación" : "Error",
                MessageBoxButtons.OK, controlado ? MessageBoxIcon.Warning : MessageBoxIcon.Error);
        }

        public static void Exito_(IWin32Window owner, string msg) =>
            MessageBox.Show(owner, msg, "Operación exitosa", MessageBoxButtons.OK, MessageBoxIcon.Information);

        public static bool Confirmar(IWin32Window owner, string msg) =>
            MessageBox.Show(owner, msg, "Confirmar", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
    }
}
