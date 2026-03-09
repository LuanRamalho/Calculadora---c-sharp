using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using System.Text.RegularExpressions;
using System.Globalization;

namespace Calculadora
{
    public partial class Form1 : Form
    {
        private TextBox txtDisplay;
        private TableLayoutPanel panelBotoes;

        public Form1()
        {
            ConfigurarInterface();
        }

        private void ConfigurarInterface()
        {
            this.Text = "Calculadora Pro";
            this.Size = new Size(340, 520);
            this.BackColor = Color.FromArgb(32, 32, 32);
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;

            txtDisplay = new TextBox { 
                Dock = DockStyle.Top, 
                Font = new Font("Segoe UI", 32, FontStyle.Regular), 
                TextAlign = HorizontalAlignment.Right,
                ReadOnly = true,
                BackColor = Color.FromArgb(32, 32, 32),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.None,
                Height = 100,
                Margin = new Padding(10)
            };

            Panel container = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10) };
            panelBotoes = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 6 };

            for (int i = 0; i < 4; i++) panelBotoes.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            for (int i = 0; i < 6; i++) panelBotoes.RowStyles.Add(new RowStyle(SizeType.Percent, 16.6F));

            // Alterado de "." para "," para alinhar com a lógica brasileira
            string[] botoes = {
                "(", ")", "sqrt", "C",
                "7", "8", "9", "/",
                "4", "5", "6", "*",
                "1", "2", "3", "-",
                "0", "!", "^", "+",
                "%", ",", "=", "←" 
            };

            foreach (var texto in botoes)
            {
                Button btn = new Button { 
                    Text = texto, 
                    Dock = DockStyle.Fill, 
                    Font = new Font("Segoe UI", 14, FontStyle.Bold),
                    FlatStyle = FlatStyle.Flat,
                    Margin = new Padding(4)
                };

                if (char.IsDigit(texto[0]) || texto == ",") {
                    btn.BackColor = Color.FromArgb(59, 59, 59);
                    btn.ForeColor = Color.White;
                } else if (texto == "=") {
                    btn.BackColor = Color.FromArgb(76, 194, 255);
                    btn.ForeColor = Color.Black;
                } else if (texto == "C" || texto == "←") {
                    btn.BackColor = Color.FromArgb(255, 121, 121);
                    btn.ForeColor = Color.White;
                } else {
                    btn.BackColor = Color.FromArgb(50, 50, 50);
                    btn.ForeColor = Color.FromArgb(76, 194, 255);
                }

                btn.FlatAppearance.BorderSize = 0;
                btn.Click += Botao_Click;
                panelBotoes.Controls.Add(btn);
            }

            container.Controls.Add(panelBotoes);
            this.Controls.Add(container);
            this.Controls.Add(txtDisplay);
        }

        private void AtualizarVisor(string texto)
        {
            if (string.IsNullOrEmpty(texto)) {
                txtDisplay.Text = "";
                return;
            }

            if (texto.EndsWith(",")) {
                txtDisplay.Text = texto;
                return;
            }

            string[] partes = Regex.Split(texto, @"([\+\-\*\/\(\)\^\!])");
            for (int i = 0; i < partes.Length; i++)
            {
                if (double.TryParse(partes[i], NumberStyles.Any, new CultureInfo("pt-BR"), out double n))
                {
                    if (partes[i].Contains(",")) {
                        int casasDecimais = partes[i].Split(',')[1].Length;
                        partes[i] = n.ToString("N" + casasDecimais, new CultureInfo("pt-BR"));
                    } else {
                        partes[i] = n.ToString("N0", new CultureInfo("pt-BR"));
                    }
                }
            }
            txtDisplay.Text = string.Join("", partes);
        }

        private void Botao_Click(object sender, EventArgs e)
        {
            string textoBotao = ((Button)sender).Text;

            if (textoBotao == "=") {
                Calcular();
            } else if (textoBotao == "C") {
                txtDisplay.Clear();
            } else if (textoBotao == "←") {
                if (txtDisplay.Text.Length > 0) {
                    string atual = txtDisplay.Text.Replace(".", "");
                    AtualizarVisor(atual.Substring(0, atual.Length - 1));
                }
            } else {
                if (textoBotao == "," && UltimoNumeroJaTemVirgula(txtDisplay.Text)) return;
                
                string charAdicionar = (textoBotao == "sqrt" ? "sqrt(" : textoBotao);
                string textoLimpo = txtDisplay.Text.Replace(".", "");
                AtualizarVisor(textoLimpo + charAdicionar);
            }
        }

        private bool UltimoNumeroJaTemVirgula(string texto)
        {
            string[] partes = Regex.Split(texto, @"[\+\-\*\/\(\)\^\!]");
            return partes[partes.Length - 1].Contains(",");
        }

        private void Calcular()
        {
            try {
                string expressaoPura = txtDisplay.Text.Replace(".", "").Replace(",", ".");
                string processada = PreProcessarExpressao(expressaoPura);
                
                DataTable table = new DataTable();
                var resultado = table.Compute(processada, string.Empty);
                
                AtualizarVisor(Convert.ToDouble(resultado).ToString("G", new CultureInfo("pt-BR")));
            } catch {
                MessageBox.Show("Erro na expressão");
            }
        }

        private string PreProcessarExpressao(string exp)
        {
            exp = Regex.Replace(exp, @"sqrt\(([^)]+)\)", m => 
                Math.Sqrt(Convert.ToDouble(new DataTable().Compute(m.Groups[1].Value.Replace(",", "."), ""))).ToString(CultureInfo.InvariantCulture));

            while (exp.Contains("^")) {
                exp = Regex.Replace(exp, @"(\d+\.?\d*)\^(\d+\.?\d*)", m =>
                    Math.Pow(double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture), 
                             double.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture)).ToString(CultureInfo.InvariantCulture));
            }

            exp = Regex.Replace(exp, @"(\d+)\!", m => Fatorial(int.Parse(m.Groups[1].Value)).ToString());
            exp = Regex.Replace(exp, @"(\d+\.?\d*)%", m => (double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) / 100).ToString(CultureInfo.InvariantCulture));

            return exp;
        }

        private long Fatorial(int n)
        {
            if (n < 0) return 0;
            if (n == 0) return 1;
            long res = 1;
            for (int i = 2; i <= n; i++) res *= i;
            return res;
        }
    }
}