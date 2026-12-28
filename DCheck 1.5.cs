using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;

class DCheckForm : Form
{
    const string Chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-=!@#$%^&*()_+";
    const int BlockSize = 1024 * 1024;
    TextBox txtPath = new TextBox { Text = @"D:\dcheck_test.txt", Location = new Point(15, 20), Width = 280 };
    TextBox txtSize = new TextBox { Text = "130", Location = new Point(15, 55), Width = 100 };
    Button btnStart = new Button { Text = "Старт", Location = new Point(125, 53), Width = 90, BackColor = Color.SeaGreen, ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
    Button btnStop = new Button { Text = "Стоп", Location = new Point(225, 53), Width = 70, BackColor = Color.IndianRed, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Enabled = false };
    ProgressBar bar = new ProgressBar { Location = new Point(15, 90), Width = 365, Height = 22 };
    Label lbl = new Label { Text = "Готов к проверке.", Location = new Point(15, 120), Width = 365 };
    volatile bool stop = false;

    [STAThread]
    static void Main() { Application.EnableVisualStyles(); Application.Run(new DCheckForm()); }

    public DCheckForm()
    {
        Text = "DCheck v1.5"; Size = new Size(410, 190); StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false;
        BackColor = Color.FromArgb(30, 34, 40); ForeColor = Color.White;
        Beep(600, 60); Beep(900, 80);

        Button btnBrowse = new Button { Text = "Обзор...", Location = new Point(305, 18), Width = 75, BackColor = Color.DimGray, FlatStyle = FlatStyle.Flat };
        btnBrowse.Click += (s, e) => { using (var d = new FolderBrowserDialog()) if (d.ShowDialog() == DialogResult.OK) txtPath.Text = Path.Combine(d.SelectedPath, "dcheck_test.txt"); };
        txtPath.KeyPress += (s, e) => Beep(750, 15); txtSize.KeyPress += (s, e) => Beep(750, 15);
        btnStop.Click += (s, e) => { Beep(400, 80); stop = true; };
        btnStart.Click += StartClick;

        Controls.AddRange(new Control[] { txtPath, btnBrowse, txtSize, btnStart, btnStop, bar, lbl });
    }

    void StartClick(object s, EventArgs e)
    {
        string p = txtPath.Text.Trim(), sz = txtSize.Text.Trim();
        if (EasterEgg(p) || EasterEgg(sz)) return;
        long gb;
        if (!long.TryParse(sz, out gb) || gb <= 0 || p == "") { Beep(300, 200); MessageBox.Show("Проверь путь и размер в ГБ!"); return; }
        btnStart.Enabled = false; btnStop.Enabled = true; stop = false; bar.Value = 0;
        new Thread(() => RunTest(p, gb)) { IsBackground = true }.Start();
    }

    void RunTest(string path, long gb)
    {
        long blocks = gb * 1024L, ok = 0;
        byte[] buf = new byte[BlockSize], rBuf = new byte[BlockSize];
        var sw = Stopwatch.StartNew();

        try
        {
            using (var fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None, BlockSize))
                for (long i = 0; i < blocks; i++)
                {
                    if (stop) { Del(path); UI(0, "Остановлено."); End(); return; }
                    Fill(buf, (int)i); fs.Write(buf, 0, BlockSize); ok = i + 1;
                    if (ok % 25 == 0 || ok == blocks)
                        UI((int)(ok * 50 / blocks), string.Format("Запись: {0}/{1} МБ ({2:F1} МБ/с)", ok, blocks, ok / Math.Max(sw.Elapsed.TotalSeconds, 0.1)));
                }

            using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None, BlockSize))
                for (long i = 0; i < blocks; i++)
                {
                    if (stop) { Del(path); UI(0, "Остановлено."); End(); return; }
                    int n = fs.Read(rBuf, 0, BlockSize); Fill(buf, (int)i);
                    if (n < BlockSize || !Eq(rBuf, buf))
                    {
                        Del(path); Beep(300, 180); Beep(200, 300);
                        string msg = string.Format("Не удалось записать указанный размер: скорее всего, ваша флешка или диск имеют меньший ресурс записи или у вас стоит китайский чип-обманка.\n\nРеальный объём: {0} МБ (~{1:F2} ГБ).", i, i / 1024.0);
                        UI(100, string.Format("ПОДДЕЛКА! Реально ~{0:F2} ГБ", i / 1024.0));
                        Invoke((Action)(() => MessageBox.Show(this, msg, "DCheck v1.5 — Подделка!", MessageBoxButtons.OK, MessageBoxIcon.Error)));
                        End(); return;
                    }
                    if (i % 50 == 0) UI(50 + (int)(i * 50 / blocks), string.Format("Проверка: {0}/{1} МБ", i, blocks));
                }

            Del(path); Beep(784, 90); Beep(1046, 160);
            UI(100, "УСПЕХ! Все " + gb + " ГБ исправны.");
            Invoke((Action)(() => MessageBox.Show(this, "Все " + gb + " ГБ прошли проверку!", "DCheck v1.5")));
        }
        catch (Exception ex)
        {
            Beep(300, 180); Beep(200, 300);
            string msg = string.Format("Ошибка: {0}\n\nНе удалось записать указанный размер: скорее всего, ваша флешка или диск имеют меньший ресурс записи или у вас стоит китайский чип-обманка.\n\nРеальный объём: {1} МБ (~{2:F2} ГБ).", ex.Message, ok, ok / 1024.0);
            UI(bar.Value, string.Format("Сбой! Реально ~{0:F2} ГБ", ok / 1024.0));
            Invoke((Action)(() => MessageBox.Show(this, msg, "DCheck v1.5 — Сбой", MessageBoxButtons.OK, MessageBoxIcon.Error)));
        }
        End();
    }

    bool EasterEgg(string s)
    {
        string c = s.ToUpperInvariant(), url = "https" + "://dalink.to/troyan_z";
        if (c.Contains("КОФЕ") || c.Contains("COFFEE") || c.Contains("DONATE"))
        {
            Beep(587, 80); Beep(784, 80); Beep(1174, 180);
            if (MessageBox.Show(this, "Окей, хорошо, можешь задонатить мне на кофе — я этого ждал!\nА после тебя, возможно, я выпущу новую версию:\n\n" + url + "\n\nОткрыть ссылку?", "DCheck v1.5", MessageBoxButtons.YesNo) == DialogResult.Yes)
                try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch { }
            return true;
        }
        if (c == "HESOYAM") { Beep(523, 80); Beep(1046, 200); MessageBox.Show("+$250,000 | HP 100% | ARMOR 100% | Сила Sprunk!"); return true; }
        if (c == "42") { Beep(880, 90); Beep(1174, 150); MessageBox.Show("Ответ на главный вопрос жизни, вселенной и реального объёма диска."); return true; }
        return false;
    }

    void UI(int v, string t) { if (!IsDisposed) Invoke((Action)(() => { bar.Value = Math.Min(100, Math.Max(0, v)); lbl.Text = t; })); }
    void End() { if (!IsDisposed) Invoke((Action)(() => { btnStart.Enabled = true; btnStop.Enabled = false; })); }
    static void Fill(byte[] b, int idx) { var r = new Random(idx ^ 0x5F3759DF); for (int i = 0; i < b.Length; i++) b[i] = (byte)Chars[r.Next(Chars.Length)]; }
    static bool Eq(byte[] a, byte[] b) { for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false; return true; }
    static void Beep(int f, int d) { try { Console.Beep(f, d); } catch { } }
    static void Del(string p) { try { if (File.Exists(p)) File.Delete(p); } catch { } }
}
