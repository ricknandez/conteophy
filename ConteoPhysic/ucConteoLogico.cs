using System;
using System.Configuration;
using System.Data;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ConteoPhysic // <-- ajusta si tu namespace es otro
{
    public partial class ucConteoLogico : UserControl
    {
        private readonly DataAccess _db;

        private readonly DataGridView dgv = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        };

        private readonly Button btnVerAE = new Button { Text = "Ver AE_ListarLotes" };
        private readonly Button btnCopiarViewer = new Button { Text = "Copiar a AE_ListarLotesVIEWER" };
        private readonly Button btnLimpiarView = new Button { Text = "Limpiar VIEWER" };
        private readonly Button btnVerViewer = new Button { Text = "Ver VIEWER" };

        private const string AE_TABLA = "dbo.AE_ListarLotes";
        private const string VIEWER_TAB = "dbo.AE_ListarLotesVIEWER";

        public ucConteoLogico()
        {
            var cs = ConfigurationManager.ConnectionStrings["DBConnectionString"].ConnectionString;
            _db = new DataAccess(cs); // tu DataAccess  :contentReference[oaicite:2]{index=2}

            var top = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 44,
                WrapContents = false,
                AutoScroll = true,
                Padding = new Padding(8)
            };

            top.Controls.AddRange(new Control[] { btnVerAE, btnCopiarViewer, btnLimpiarView, btnVerViewer });

            Controls.Add(dgv);
            Controls.Add(top);

            btnVerAE.Click += async (s, e) => await VerAEAsync();
            btnVerViewer.Click += async (s, e) => await VerViewerAsync();
            btnCopiarViewer.Click += async (s, e) => await CopiarAViewerAsync();
            btnLimpiarView.Click += async (s, e) => await LimpiarViewerAsync();
        }

        private async Task VerAEAsync()
        {
            string sql = $"SELECT * FROM {AE_TABLA}";
            dgv.DataSource = await _db.QueryAsync(sql);
        }

        private async Task VerViewerAsync()
        {
            string sql = $@"
IF OBJECT_ID('{VIEWER_TAB}','U') IS NULL
    SELECT TOP 0 * FROM {AE_TABLA};
ELSE
    SELECT * FROM {VIEWER_TAB};";
            dgv.DataSource = await _db.QueryAsync(sql);
        }

        private async Task CopiarAViewerAsync()
        {
            string sql = $@"
IF OBJECT_ID('{VIEWER_TAB}','U') IS NULL
BEGIN
    SELECT TOP 0 * INTO {VIEWER_TAB} FROM {AE_TABLA};
END;

TRUNCATE TABLE {VIEWER_TAB};
INSERT INTO {VIEWER_TAB} SELECT * FROM {AE_TABLA};";
            await _db.ExecAsync(sql);
            MessageBox.Show("Copia realizada a AE_ListarLotesVIEWER.", "OK", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private async Task LimpiarViewerAsync()
        {
            string sql = $@"
IF OBJECT_ID('{VIEWER_TAB}','U') IS NOT NULL
    TRUNCATE TABLE {VIEWER_TAB};";
            await _db.ExecAsync(sql);
            MessageBox.Show("VIEWER limpiado.", "OK", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
