using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Consultorio.Presentacion
{
    /// <summary>Paginación sencilla para un DataGridView (barra con Anterior / Siguiente).</summary>
    internal class Paginador<T> : Panel
    {
        private readonly DataGridView _grid;
        private readonly Label _info;
        private readonly Button _anterior, _siguiente;
        private List<T> _datos = new List<T>();
        private int _pagina;

        public int TamanoPagina { get; set; } = 12;

        public Paginador(DataGridView grid)
        {
            _grid = grid;
            Dock = DockStyle.Bottom;
            Height = 46;
            BackColor = Tema.Tarjeta;
            Padding = new Padding(8, 6, 8, 4);

            _siguiente = Tema.BotonSecundario("Siguiente ▶", (s, e) => IrA(_pagina + 1), 110);
            _anterior = Tema.BotonSecundario("◀ Anterior", (s, e) => IrA(_pagina - 1), 110);
            _siguiente.Dock = DockStyle.Right;
            _anterior.Dock = DockStyle.Right;
            _info = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Tema.TextoSuave };

            Controls.Add(_info);
            Controls.Add(_anterior);
            Controls.Add(_siguiente);
        }

        public void Cargar(IEnumerable<T> datos)
        {
            _datos = datos?.ToList() ?? new List<T>();
            IrA(0);
        }

        public T Seleccionado =>
            _grid.CurrentRow != null && _grid.CurrentRow.DataBoundItem is T ? (T)_grid.CurrentRow.DataBoundItem : default(T);

        private int TotalPaginas => Math.Max(1, (int)Math.Ceiling(_datos.Count / (double)TamanoPagina));

        private void IrA(int pagina)
        {
            _pagina = Math.Max(0, Math.Min(pagina, TotalPaginas - 1));
            _grid.DataSource = _datos.Skip(_pagina * TamanoPagina).Take(TamanoPagina).ToList();
            _info.Text = string.Format("Página {0} de {1}   •   {2} registro(s)", _pagina + 1, TotalPaginas, _datos.Count);
            _anterior.Enabled = _pagina > 0;
            _siguiente.Enabled = _pagina < TotalPaginas - 1;
        }
    }
}
