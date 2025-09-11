using System;
using System.Data;
using System.Windows.Forms;

namespace ConteoPhysic
{
    public partial class FormMain : Form
    {
        public FormMain()
        {
            InitializeComponent();
            Text = $"Módulo Principal - {Session.LogonName} (Planta {Session.Sucursal}, Tipo {Session.TypeAut})";
            LoadModules();
        }

        private void LoadModules()
        {
            var tabReportes = CreateTabIfMissing("REPORTES");
            var tabAlta = CreateTabIfMissing("ALTA CONTEO");
            var tabLogico = CreateTabIfMissing("CONTEOLOG");

            tabReportes.Controls.Clear();
            tabAlta.Controls.Clear();
            tabLogico.Controls.Clear();

            // Cargar UserControls
            var ucRpt = new ucReportes { Dock = DockStyle.Fill };
            var ucAlta = new ucAltaConteo { Dock = DockStyle.Fill };
            var ucLog = new ucConteoLogico { Dock = DockStyle.Fill };

            tabReportes.Controls.Add(ucRpt);
            tabAlta.Controls.Add(ucAlta);
            tabLogico.Controls.Add(ucLog);
        }

        private TabPage CreateTabIfMissing(string title)
        {
            foreach (TabPage tp in tabControl1.TabPages)
            {
                if (string.Equals(tp.Text, title, StringComparison.OrdinalIgnoreCase))
                    return tp;
            }
            var page = new TabPage(title);
            tabControl1.TabPages.Add(page);
            return page;
        }

        private void btnSalir_Click(object sender, EventArgs e)
        {
            this.Hide();
            using (var login = new FormLogin())
            {
                var result = login.ShowDialog();
                if (result == DialogResult.OK)
                {
                    this.Show();
                }
                else
                {
                    this.Close();
                }
            }
        }
    }
}
