using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace RentaCarExpress
{
    // ===================== PUNTO DE ENTRADA =====================
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();
            Application.Run(new frmAlquiler());
        }
    }

    // ===================== MODELOS =====================

    /// <summary>Vehículo disponible para alquiler.</summary>
    public record Vehiculo(string Nombre, decimal PrecioDia);

    /// <summary>Un alquiler registrado.</summary>
    public class Alquiler
    {
        public string Cliente { get; init; } = "";
        public string Cedula { get; init; } = "";
        public string Vehiculo { get; init; } = "";
        public int Dias { get; init; }
        public decimal Subtotal { get; init; }
        public decimal Itbis { get; init; }
        public decimal Total => Subtotal + Itbis;
    }

    // ===================== FORMULARIO PRINCIPAL =====================
    public class frmAlquiler : Form
    {
        private const decimal TasaItbis = 0.18m;      // ITBIS 18 %
        private const decimal CostoSeguroDia = 300m;  // RD$ por día
        private const decimal CostoGpsDia = 150m;     // RD$ por día

        private readonly List<Vehiculo> vehiculos = new()
        {
            new Vehiculo("Kia Picanto",     1300m),
            new Vehiculo("Toyota Corolla",  1800m),
            new Vehiculo("Honda Civic",     2000m),
            new Vehiculo("Hyundai Tucson",  2800m),
            new Vehiculo("Toyota Hilux",    3500m)
        };

        private readonly BindingList<Alquiler> alquileres = new();

        // Controles
        private readonly TextBox txtCliente = new();
        private readonly TextBox txtCedula = new();
        private readonly ComboBox cmbVehiculo = new();
        private readonly Label lblPrecioDia = new();
        private readonly NumericUpDown nudDias = new();
        private readonly CheckBox chkSeguro = new();
        private readonly CheckBox chkGps = new();
        private readonly Label lblSubtotal = new();
        private readonly Label lblItbis = new();
        private readonly Label lblTotal = new();
        private readonly Button btnCalcular = new();
        private readonly Button btnRegistrar = new();
        private readonly Button btnLimpiar = new();
        private readonly Button btnSalir = new();
        private readonly DataGridView dgvAlquileres = new();
        private readonly Label lblTotalGeneral = new();

        public frmAlquiler()
        {
            ConstruirInterfaz();
            ConfigurarGrid();
            CargarVehiculos();
            LimpiarCampos();
            MostrarResumen(null);
            ActualizarTotales();
        }

        // ---------- Construcción de la interfaz ----------

        private static Label Etiqueta(string texto, int x, int y) =>
            new() { Text = texto, AutoSize = true, Location = new Point(x, y) };

        private static Label EtiquetaValor(Label lbl, int x, int y, int ancho, int alto, float tamano, bool negrita)
        {
            lbl.Location = new Point(x, y);
            lbl.Size = new Size(ancho, alto);
            lbl.TextAlign = ContentAlignment.MiddleRight;
            lbl.Text = "RD$ 0.00";
            lbl.Font = new Font("Segoe UI", tamano, negrita ? FontStyle.Bold : FontStyle.Regular);
            return lbl;
        }

        private static void ConfigurarBoton(Button b, string texto, int x, EventHandler click)
        {
            b.Text = texto;
            b.Location = new Point(x, 180);
            b.Size = new Size(95, 35);
            b.UseVisualStyleBackColor = true;
            b.Click += click;
        }

        private void ConstruirInterfaz()
        {
            Text = "RentaCarExpress - Alquiler de vehículos";
            ClientSize = new Size(852, 580);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;

            // --- Datos del cliente ---
            var gbCliente = new GroupBox
            {
                Text = "Datos del cliente",
                Location = new Point(12, 12),
                Size = new Size(400, 105)
            };
            txtCliente.Location = new Point(110, 29);
            txtCliente.Size = new Size(270, 23);
            txtCliente.MaxLength = 60;
            txtCedula.Location = new Point(110, 64);
            txtCedula.Size = new Size(270, 23);
            txtCedula.MaxLength = 13;
            txtCedula.PlaceholderText = "000-0000000-0";
            gbCliente.Controls.AddRange(new Control[]
            {
                Etiqueta("Nombre:", 15, 32), txtCliente,
                Etiqueta("Cédula:", 15, 67), txtCedula
            });

            // --- Datos del alquiler ---
            var gbAlquiler = new GroupBox
            {
                Text = "Datos del alquiler",
                Location = new Point(12, 127),
                Size = new Size(400, 195)
            };
            cmbVehiculo.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbVehiculo.Location = new Point(110, 29);
            cmbVehiculo.Size = new Size(270, 23);
            cmbVehiculo.SelectedIndexChanged += (s, e) => ActualizarPrecioDia();

            lblPrecioDia.AutoSize = true;
            lblPrecioDia.Location = new Point(110, 67);
            lblPrecioDia.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            lblPrecioDia.Text = "RD$ 0.00";

            nudDias.Location = new Point(110, 99);
            nudDias.Size = new Size(80, 23);
            nudDias.Minimum = 1;
            nudDias.Maximum = 90;
            nudDias.Value = 1;

            chkSeguro.AutoSize = true;
            chkSeguro.Location = new Point(15, 140);
            chkSeguro.Text = "Seguro (RD$ 300 / día)";
            chkGps.AutoSize = true;
            chkGps.Location = new Point(210, 140);
            chkGps.Text = "GPS (RD$ 150 / día)";

            gbAlquiler.Controls.AddRange(new Control[]
            {
                Etiqueta("Vehículo:", 15, 32), cmbVehiculo,
                Etiqueta("Precio por día:", 15, 67), lblPrecioDia,
                Etiqueta("Días:", 15, 102), nudDias,
                chkSeguro, chkGps
            });

            // --- Resumen ---
            var gbResumen = new GroupBox
            {
                Text = "Resumen",
                Location = new Point(430, 12),
                Size = new Size(410, 150)
            };
            var lblTotalTxt = Etiqueta("Total a pagar:", 15, 105);
            lblTotalTxt.Font = new Font("Segoe UI", 11F, FontStyle.Bold);

            gbResumen.Controls.AddRange(new Control[]
            {
                Etiqueta("Subtotal:", 15, 32), EtiquetaValor(lblSubtotal, 200, 32, 195, 15, 9F, false),
                Etiqueta("ITBIS (18 %):", 15, 67), EtiquetaValor(lblItbis, 200, 67, 195, 15, 9F, false),
                lblTotalTxt, EtiquetaValor(lblTotal, 170, 105, 225, 20, 11F, true)
            });

            // --- Botones ---
            ConfigurarBoton(btnCalcular, "Calcular", 430, btnCalcular_Click);
            ConfigurarBoton(btnRegistrar, "Registrar", 535, btnRegistrar_Click);
            ConfigurarBoton(btnLimpiar, "Limpiar", 640, btnLimpiar_Click);
            ConfigurarBoton(btnSalir, "Salir", 745, btnSalir_Click);

            // --- Tabla ---
            dgvAlquileres.Location = new Point(12, 335);
            dgvAlquileres.Size = new Size(828, 200);
            dgvAlquileres.AllowUserToAddRows = false;
            dgvAlquileres.AllowUserToDeleteRows = false;
            dgvAlquileres.ReadOnly = true;
            dgvAlquileres.RowHeadersVisible = false;
            dgvAlquileres.SelectionMode = DataGridViewSelectionMode.FullRowSelect;

            // --- Total general ---
            lblTotalGeneral.AutoSize = true;
            lblTotalGeneral.Location = new Point(12, 548);
            lblTotalGeneral.Font = new Font("Segoe UI", 9F, FontStyle.Bold);

            Controls.AddRange(new Control[]
            {
                gbCliente, gbAlquiler, gbResumen,
                btnCalcular, btnRegistrar, btnLimpiar, btnSalir,
                dgvAlquileres, lblTotalGeneral
            });
        }

        private void ConfigurarGrid()
        {
            dgvAlquileres.AutoGenerateColumns = false;
            dgvAlquileres.Columns.Clear();

            dgvAlquileres.Columns.Add(Columna("Cliente", nameof(Alquiler.Cliente), 170));
            dgvAlquileres.Columns.Add(Columna("Cédula", nameof(Alquiler.Cedula), 110));
            dgvAlquileres.Columns.Add(Columna("Vehículo", nameof(Alquiler.Vehiculo), 130));
            dgvAlquileres.Columns.Add(Columna("Días", nameof(Alquiler.Dias), 50));
            dgvAlquileres.Columns.Add(Columna("Subtotal", nameof(Alquiler.Subtotal), 100, "N2"));
            dgvAlquileres.Columns.Add(Columna("ITBIS", nameof(Alquiler.Itbis), 90, "N2"));
            dgvAlquileres.Columns.Add(Columna("Total", nameof(Alquiler.Total), 100, "N2"));

            dgvAlquileres.DataSource = alquileres;
        }

        private static DataGridViewTextBoxColumn Columna(string titulo, string propiedad, int ancho, string? formato = null)
        {
            var col = new DataGridViewTextBoxColumn
            {
                HeaderText = titulo,
                DataPropertyName = propiedad,
                Width = ancho,
                ReadOnly = true
            };
            if (formato != null)
            {
                col.DefaultCellStyle.Format = formato;
                col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            }
            return col;
        }

        private void CargarVehiculos()
        {
            cmbVehiculo.DataSource = vehiculos;
            cmbVehiculo.DisplayMember = nameof(Vehiculo.Nombre);
            cmbVehiculo.SelectedIndex = 0;
            ActualizarPrecioDia();
        }

        // ---------- Lógica ----------

        private void ActualizarPrecioDia()
        {
            if (cmbVehiculo.SelectedItem is Vehiculo v)
                lblPrecioDia.Text = $"RD$ {v.PrecioDia:N2}";
        }

        /// <summary>Valida los datos y construye el alquiler. Devuelve null si hay un error.</summary>
        private Alquiler? CrearAlquiler()
        {
            string cliente = txtCliente.Text.Trim();
            string cedula = txtCedula.Text.Trim().Replace("-", "");

            if (cliente.Length == 0)
            {
                Aviso("Ingrese el nombre del cliente.", txtCliente);
                return null;
            }

            if (cedula.Length != 11 || !cedula.All(char.IsDigit))
            {
                Aviso("La cédula debe tener 11 dígitos (con o sin guiones).", txtCedula);
                return null;
            }

            if (cmbVehiculo.SelectedItem is not Vehiculo vehiculo)
            {
                Aviso("Seleccione un vehículo.", cmbVehiculo);
                return null;
            }

            int dias = (int)nudDias.Value;

            decimal costoDia = vehiculo.PrecioDia
                             + (chkSeguro.Checked ? CostoSeguroDia : 0m)
                             + (chkGps.Checked ? CostoGpsDia : 0m);

            decimal subtotal = costoDia * dias;
            decimal itbis = Math.Round(subtotal * TasaItbis, 2);

            return new Alquiler
            {
                Cliente = cliente,
                Cedula = $"{cedula[..3]}-{cedula.Substring(3, 7)}-{cedula[10]}",
                Vehiculo = vehiculo.Nombre,
                Dias = dias,
                Subtotal = subtotal,
                Itbis = itbis
            };
        }

        private static void Aviso(string mensaje, Control control)
        {
            MessageBox.Show(mensaje, "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            control.Focus();
        }

        private void MostrarResumen(Alquiler? a)
        {
            lblSubtotal.Text = a == null ? "RD$ 0.00" : $"RD$ {a.Subtotal:N2}";
            lblItbis.Text = a == null ? "RD$ 0.00" : $"RD$ {a.Itbis:N2}";
            lblTotal.Text = a == null ? "RD$ 0.00" : $"RD$ {a.Total:N2}";
        }

        private void ActualizarTotales()
        {
            decimal ingresos = alquileres.Sum(a => a.Total);
            lblTotalGeneral.Text = $"Alquileres registrados: {alquileres.Count}   |   Ingresos totales: RD$ {ingresos:N2}";
        }

        private void LimpiarCampos()
        {
            txtCliente.Clear();
            txtCedula.Clear();
            cmbVehiculo.SelectedIndex = 0;
            nudDias.Value = 1;
            chkSeguro.Checked = false;
            chkGps.Checked = false;
            txtCliente.Focus();
        }

        // ---------- Eventos de los botones ----------

        private void btnCalcular_Click(object? sender, EventArgs e)
        {
            var alquiler = CrearAlquiler();
            if (alquiler != null)
                MostrarResumen(alquiler);
        }

        private void btnRegistrar_Click(object? sender, EventArgs e)
        {
            var alquiler = CrearAlquiler();
            if (alquiler == null) return;

            alquileres.Add(alquiler);
            MostrarResumen(alquiler);
            ActualizarTotales();

            MessageBox.Show($"Alquiler registrado para {alquiler.Cliente}.\nTotal a pagar: RD$ {alquiler.Total:N2}",
                            "Registro exitoso", MessageBoxButtons.OK, MessageBoxIcon.Information);
            LimpiarCampos();
        }

        private void btnLimpiar_Click(object? sender, EventArgs e)
        {
            LimpiarCampos();
            MostrarResumen(null);
        }

        private void btnSalir_Click(object? sender, EventArgs e)
        {
            var r = MessageBox.Show("¿Desea salir de la aplicación?", "Salir",
                                    MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (r == DialogResult.Yes)
                Close();
        }
    }
}
