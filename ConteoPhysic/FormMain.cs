using System;
using System.Windows.Forms;

namespace ConteoPhysic
{
    public partial class FormMain : Form
    {
        private int _busyRefs = 0;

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
           // var tabLogico = CreateTabIfMissing("CONTEOLOG");

            tabReportes.Controls.Clear();
            tabAlta.Controls.Clear();
           // tabLogico.Controls.Clear();

            var ucRpt = new ucReportes { Dock = DockStyle.Fill };
            var ucAlta = new ucAltaConteo { Dock = DockStyle.Fill };
          //  var ucLog = new ucConteoLogico { Dock = DockStyle.Fill }; // si lo tienes

            // Suscripción a BusyChanged → bloquea Salir y tabs
            ucRpt.BusyChanged += SetGlobalBusy;
            ucAlta.BusyChanged += SetGlobalBusy;
            // ucLog.BusyChanged += SetGlobalBusy; // si implementas en ese UC

            tabReportes.Controls.Add(ucRpt);
            tabAlta.Controls.Add(ucAlta);
           // tabLogico.Controls.Add(ucLog);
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

        private void SetGlobalBusy(bool busy)
        {
            if (IsHandleCreated && InvokeRequired)
            {
                BeginInvoke(new Action(() => SetGlobalBusy(busy)));
                return;
            }

            _busyRefs += busy ? 1 : -1;
            if (_busyRefs < 0) _busyRefs = 0;

            btnSalir.Enabled = (_busyRefs == 0);
            tabControl1.Enabled = (_busyRefs == 0); // opcional
        }

        private void btnSalir_Click(object sender, EventArgs e)
        {
            if (_busyRefs > 0)
            {
                MessageBox.Show("Hay procesos en ejecución. Espera a que terminen antes de cerrar sesión.",
                    "Proceso en curso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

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
