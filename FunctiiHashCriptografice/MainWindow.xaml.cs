using Microsoft.Win32;
using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace FunctiiHashCriptografice
{
    public partial class MainWindow : Window
    {
        private CancellationTokenSource cts;

        public MainWindow()
        {
            InitializeComponent();
        }

        // Deschide dialogul pentru alegerea fisierului
        private void Browse_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dlg = new OpenFileDialog();
            if (dlg.ShowDialog() == true)
            {
                txtPath.Text = dlg.FileName;
                txtHash.Clear();
                txtStatus.Text = "Status: gata";
            }
        }

        // Creeaza algoritmul hash in functie de selectie
        private static HashAlgorithm CreateAlgo(string name)
        {
            switch (name)
            {
                case "MD5":
                    return MD5.Create();
                case "RIPEMD160":
                    return RIPEMD160.Create();
                case "SHA1":
                    return SHA1.Create();
                case "SHA256":
                    return SHA256.Create();
                case "SHA384":
                    return SHA384.Create();
                case "SHA512":
                    return SHA512.Create();
                default:
                    return SHA256.Create();
            }
        }

        // Conversie byte[] -> string hexazecimal
        private static string ToHex(byte[] bytes)
        {
            StringBuilder sb = new StringBuilder(bytes.Length * 2);
            for (int i = 0; i < bytes.Length; i++)
                sb.Append(bytes[i].ToString("x2"));
            return sb.ToString();
        }

        // Calcul hash asincron cu raportare progres
        private static async Task<string> ComputeHashAsync(
            string path,
            string algoName,
            IProgress<int> progress,
            CancellationToken token)
        {
            using (HashAlgorithm algo = CreateAlgo(algoName))
            {
                const int bufferSize = 1024 * 1024;
                byte[] buffer = new byte[bufferSize];

                long total = new FileInfo(path).Length;
                long done = 0;

                using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read))
                {
                    int read;
                    while ((read = await fs.ReadAsync(buffer, 0, buffer.Length, token)) > 0)
                    {
                        algo.TransformBlock(buffer, 0, read, null, 0);
                        done += read;

                        if (total > 0)
                        {
                            int procent = (int)(done * 100 / total);
                            progress.Report(procent);
                        }
                    }
                }

                algo.TransformFinalBlock(new byte[0], 0, 0);
                return ToHex(algo.Hash);
            }
        }

        // Porneste calculul hash
        private async void Compute_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtPath.Text) || !File.Exists(txtPath.Text))
            {
                MessageBox.Show("Selecteaza un fisier valid.");
                return;
            }

            ComboBoxItem item = cmbAlgo.SelectedItem as ComboBoxItem;
            if (item == null)
            {
                MessageBox.Show("Selecteaza un algoritm.");
                return;
            }

            string algoName = item.Content.ToString();

            if (cts != null)
                cts.Cancel();

            cts = new CancellationTokenSource();

            btnCompute.IsEnabled = false;
            txtHash.Clear();
            bar.Value = 0;
            bar.Visibility = Visibility.Visible;
            txtStatus.Text = "Status: se calculeaza...";

            Progress<int> progress = new Progress<int>(p => bar.Value = p);

            try
            {
                string result = await ComputeHashAsync(
                    txtPath.Text,
                    algoName,
                    progress,
                    cts.Token);

                txtHash.Text = result;
                txtStatus.Text = "Status: finalizat (" + algoName + ")";
            }
            catch (OperationCanceledException)
            {
                txtStatus.Text = "Status: anulat";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Eroare: " + ex.Message);
                txtStatus.Text = "Status: eroare";
            }
            finally
            {
                btnCompute.IsEnabled = true;
                bar.Visibility = Visibility.Collapsed;
            }
        }

        // Copiaza rezultatul 
        private void Copy_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrWhiteSpace(txtHash.Text))
            {
                Clipboard.SetText(txtHash.Text);
                txtStatus.Text = "Status: copiat in clipboard";
            }
            else
            {
                txtStatus.Text = "Status: nimic de copiat";
            }
        }
    }
}
