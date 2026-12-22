// Bộ cài Việt hóa Phasmophobia v0.21.0.0 - cài đặt và khôi phục
// Không chứa file gốc của game: gói vá chỉ gồm chữ tiếng Việt, hình chữ mới và lệnh chép từ file của người dùng.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("Viet hoa Phasmophobia")]
[assembly: AssemblyProduct("Viet hoa Phasmophobia v0.21.0.0")]
[assembly: AssemblyCompany(Info.Author)]
[assembly: AssemblyCopyright(Info.Author)]
[assembly: AssemblyVersion("1.0.0.0")]

class Op { public long Src; public int Len; public byte[] Raw; }
class Region { public long Off; public int OldLen, NewLen; public byte[] OldSha, NewSha; public List<Op> Ops = new List<Op>(); }
class GameFile { public string Name; public long OldSize, NewSize; public List<Region> Regions = new List<Region>(); }
enum State { Original, Installed, Interrupted, Unknown }
class UserError : Exception { public UserError(string m) : base(m) { } }

class Patcher
{
    readonly string data, backup;
    readonly Action<string> log;
    readonly List<GameFile> files;
    string Marker { get { return Path.Combine(backup, "DANG_GHI.txt"); } }

    public Patcher(string gameDir, Action<string> log)
    {
        this.log = log;
        data = Path.Combine(gameDir, "Phasmophobia_Data");
        backup = Path.Combine(gameDir, "VietHoa_Backup");
        files = LoadPatch();
        foreach (GameFile f in files)
            if (!File.Exists(PathOf(f))) throw new UserError("Không tìm thấy " + f.Name + ".\nHãy đặt file này vào thư mục có Phasmophobia.exe.");
    }

    string PathOf(GameFile f) { return Path.Combine(data, f.Name); }
    string BackupOf(GameFile f, int i) { return Path.Combine(backup, f.Name + "." + i + ".bak"); }

    static List<GameFile> LoadPatch()
    {
        List<GameFile> list = new List<GameFile>();
        using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("patch"))
        using (GZipStream z = new GZipStream(s, CompressionMode.Decompress))
        using (BinaryReader r = new BinaryReader(new BufferedStream(z, 1 << 16)))
        {
            if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "PVH1") throw new Exception("Gói vá hỏng");
            int nf = r.ReadInt32();
            while (nf-- > 0)
            {
                GameFile f = new GameFile();
                f.Name = Encoding.ASCII.GetString(r.ReadBytes(r.ReadInt32()));
                f.OldSize = r.ReadInt64(); f.NewSize = r.ReadInt64();
                int nr = r.ReadInt32();
                while (nr-- > 0)
                {
                    Region g = new Region();
                    g.Off = r.ReadInt64(); g.OldLen = r.ReadInt32(); g.NewLen = r.ReadInt32();
                    g.OldSha = r.ReadBytes(32); g.NewSha = r.ReadBytes(32);
                    int no = r.ReadInt32();
                    while (no-- > 0)
                    {
                        Op o = new Op();
                        if (r.ReadInt32() == 1) { o.Src = r.ReadInt64(); o.Len = r.ReadInt32(); }
                        else { o.Len = r.ReadInt32(); o.Raw = r.ReadBytes(o.Len); }
                        g.Ops.Add(o);
                    }
                    f.Regions.Add(g);
                }
                list.Add(f);
            }
        }
        return list;
    }

    static byte[] ReadAt(FileStream fs, long off, int len)
    {
        byte[] b = new byte[len]; fs.Position = off; int k = 0;
        while (k < len) { int n = fs.Read(b, k, len - k); if (n <= 0) throw new EndOfStreamException(); k += n; }
        return b;
    }
    static byte[] Sha(byte[] b) { using (SHA256 h = SHA256.Create()) return h.ComputeHash(b); }
    static bool Same(byte[] a, byte[] b) { if (a.Length != b.Length) return false; for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false; return true; }

    public State Detect()
    {
        if (File.Exists(Marker)) return State.Interrupted;
        bool old = true, now = true;
        foreach (GameFile f in files)
            using (FileStream fs = new FileStream(PathOf(f), FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                if (fs.Length != f.OldSize) old = false;
                if (fs.Length != f.NewSize) now = false;
                if (!old && !now) return State.Unknown;
                foreach (Region g in f.Regions)
                {
                    if (old && g.OldLen > 0 && !Same(Sha(ReadAt(fs, g.Off, g.OldLen)), g.OldSha)) old = false;
                    if (now && !Same(Sha(ReadAt(fs, g.Off, g.NewLen)), g.NewSha)) now = false;
                    if (!old && !now) return State.Unknown;
                }
            }
        return old ? State.Original : State.Installed;
    }

    static void CheckGameClosed()
    {
        if (Process.GetProcessesByName("Phasmophobia").Length > 0) throw new UserError("Game đang chạy. Hãy tắt hẳn game rồi thử lại.");
    }

    public void Install()
    {
        CheckGameClosed();
        log("Đang kiểm tra file game...");
        State st = Detect();
        if (st == State.Installed) { log("Bản Việt hóa đã được cài rồi."); return; }
        if (st == State.Interrupted) { log("Lần ghi trước bị gián đoạn, đang khôi phục trước..."); WriteBack(); }
        if (st == State.Unknown) throw new UserError("File game không khớp phiên bản v0.21.0.0 gốc, hoặc đã bị sửa bởi bản mod khác.\nChưa có gì bị thay đổi.");

        // Tính sẵn mọi dữ liệu mới trong bộ nhớ và kiểm tra trước khi ghi
        log("Đang chuẩn bị chữ và font tiếng Việt...");
        Dictionary<Region, byte[]> made = new Dictionary<Region, byte[]>();
        Directory.CreateDirectory(backup);
        foreach (GameFile f in files)
            using (FileStream fs = new FileStream(PathOf(f), FileMode.Open, FileAccess.Read, FileShare.Read))
                for (int i = 0; i < f.Regions.Count; i++)
                {
                    Region g = f.Regions[i];
                    MemoryStream m = new MemoryStream(g.NewLen);
                    foreach (Op o in g.Ops) { byte[] b = o.Raw ?? ReadAt(fs, o.Src, o.Len); m.Write(b, 0, b.Length); }
                    byte[] res = m.ToArray();
                    if (res.Length != g.NewLen || !Same(Sha(res), g.NewSha)) throw new UserError("File game khác bản v0.21.0.0 gốc.\nChưa có gì bị thay đổi.");
                    made[g] = res;
                    if (g.OldLen > 0)
                    {
                        File.WriteAllBytes(BackupOf(f, i), ReadAt(fs, g.Off, g.OldLen));
                        if (!Same(Sha(File.ReadAllBytes(BackupOf(f, i))), g.OldSha)) throw new UserError("Sao lưu không thành công.\nChưa có gì bị thay đổi.");
                    }
                }
        log("Đã sao lưu vào thư mục VietHoa_Backup.");

        File.WriteAllText(Marker, "Dang ghi file game. Neu thay file nay, hay chay bo cai va bam Khoi phuc.");
        try
        {
            log("Đang cài đặt...");
            // Ghi từ cuối danh sách: phần nối thêm trước, phần đầu file sau cùng
            foreach (GameFile f in files)
                using (FileStream fs = new FileStream(PathOf(f), FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                {
                    List<Region> order = new List<Region>(f.Regions);
                    order.Sort(delegate(Region a, Region b) { return b.Off.CompareTo(a.Off); });
                    foreach (Region g in order) { fs.Position = g.Off; fs.Write(made[g], 0, g.NewLen); }
                    fs.Flush(true);
                    if (fs.Length != f.NewSize) throw new IOException("Dung lượng sau khi ghi không đúng");
                }
            File.Delete(Marker);
            log("Đang kiểm tra lại...");
            if (Detect() != State.Installed) throw new IOException("Kiểm tra sau khi ghi không khớp");
        }
        catch
        {
            log("Có lỗi, đang tự khôi phục bản gốc...");
            WriteBack();
            throw;
        }
        log("XONG! Mở game và để ngôn ngữ English để thấy tiếng Việt.");
    }

    public void Restore()
    {
        CheckGameClosed();
        log("Đang kiểm tra file game...");
        State st = Detect();
        if (st == State.Original) { log("Game đang là bản gốc, không cần khôi phục."); return; }
        if (st == State.Unknown) throw new UserError("File game không phải bản Việt hóa này (có thể game đã cập nhật).\nKhông khôi phục để tránh làm hỏng game. Nếu game lỗi, hãy cài lại hoặc kiểm tra file trên Steam.");
        WriteBack();
        log("XONG! Đã khôi phục bản gốc.");
    }

    void WriteBack()
    {
        // Kiểm tra toàn bộ bản sao lưu trước khi ghi bất cứ thứ gì
        foreach (GameFile f in files)
            for (int i = 0; i < f.Regions.Count; i++)
                if (f.Regions[i].OldLen > 0 && (!File.Exists(BackupOf(f, i)) || !Same(Sha(File.ReadAllBytes(BackupOf(f, i))), f.Regions[i].OldSha)))
                    throw new UserError("Bản sao lưu trong VietHoa_Backup bị thiếu hoặc hỏng.\nHãy cài lại game hoặc kiểm tra file trên Steam.");
        log("Đang khôi phục...");
        File.WriteAllText(Marker, "Dang ghi file game. Neu thay file nay, hay chay bo cai va bam Khoi phuc.");
        foreach (GameFile f in files)
            using (FileStream fs = new FileStream(PathOf(f), FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                for (int i = 0; i < f.Regions.Count; i++)
                    if (f.Regions[i].OldLen > 0) { byte[] b = File.ReadAllBytes(BackupOf(f, i)); fs.Position = f.Regions[i].Off; fs.Write(b, 0, b.Length); }
                fs.SetLength(f.OldSize);
                fs.Flush(true);
            }
        File.Delete(Marker);
        if (Detect() != State.Original) throw new IOException("Kiểm tra sau khi khôi phục không khớp");
    }
}

class MainForm : Form
{
    readonly Button install = new Button(), restore = new Button(), browse = new Button();
    readonly TextBox dir = new TextBox(), box = new TextBox();

    public MainForm(string start)
    {
        Text = "Việt hóa Phasmophobia v0.21.0.0";
        Font = new Font("Segoe UI", 10f);
        ClientSize = new Size(560, 380); FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen;
        Label title = new Label(); title.Text = "Việt hóa Phasmophobia"; title.Font = new Font("Segoe UI", 18f, FontStyle.Bold); title.SetBounds(16, 12, 520, 38);
        Label by = new Label(); by.Text = "Dành cho v0.21.0.0  •  Thực hiện: " + Info.Author; by.SetBounds(20, 52, 520, 24);
        dir.SetBounds(20, 86, 420, 28); dir.ReadOnly = true; dir.Text = start;
        browse.Text = "Chọn..."; browse.SetBounds(450, 84, 90, 30); browse.Click += delegate { Pick(); };
        install.Text = "Cài Việt hóa"; install.SetBounds(20, 126, 255, 46); install.Click += delegate { Run(true); };
        restore.Text = "Khôi phục bản gốc"; restore.SetBounds(285, 126, 255, 46); restore.Click += delegate { Run(false); };
        box.SetBounds(20, 186, 520, 178); box.Multiline = true; box.ReadOnly = true; box.ScrollBars = ScrollBars.Vertical;
        Controls.AddRange(new Control[] { title, by, dir, browse, install, restore, box });
        Log(Program.IsGame(start) ? "Đã tìm thấy game. Hãy tắt game trước khi cài." : "Chưa thấy game. Bấm Chọn... và chọn thư mục có Phasmophobia.exe.");
    }
    void Log(string s) { if (InvokeRequired) { Invoke((Action)delegate { Log(s); }); return; } box.AppendText(s.Replace("\n", "\r\n") + "\r\n"); }
    void Pick()
    {
        using (FolderBrowserDialog d = new FolderBrowserDialog())
        {
            d.Description = "Chọn thư mục có Phasmophobia.exe";
            if (d.ShowDialog(this) != DialogResult.OK) return;
            if (Program.IsGame(d.SelectedPath)) { dir.Text = d.SelectedPath; Log("Đã chọn: " + d.SelectedPath); } else Log("Thư mục này không có Phasmophobia.exe.");
        }
    }
    void Run(bool doInstall)
    {
        if (!Program.IsGame(dir.Text)) { Pick(); if (!Program.IsGame(dir.Text)) return; }
        string path = dir.Text; install.Enabled = restore.Enabled = browse.Enabled = ControlBox = false;
        Thread t = new Thread((ThreadStart)delegate
        {
            string err = Program.Do(path, doInstall, Log);
            Invoke((Action)delegate
            {
                install.Enabled = restore.Enabled = browse.Enabled = ControlBox = true;
                if (err != null) MessageBox.Show(this, err, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            });
        });
        t.Start();
    }
}

static class Program
{
    public static bool IsGame(string d) { return !string.IsNullOrEmpty(d) && File.Exists(Path.Combine(d, "Phasmophobia.exe")) && Directory.Exists(Path.Combine(d, "Phasmophobia_Data")); }

    public static string Do(string dir, bool install, Action<string> log)
    {
        try { Patcher p = new Patcher(dir, log); if (install) p.Install(); else p.Restore(); return null; }
        catch (UserError e) { log("LỖI: " + e.Message); return e.Message; }
        catch (UnauthorizedAccessException) { string m = "Không có quyền ghi vào thư mục game.\nHãy bấm chuột phải vào file này và chọn Run as administrator."; log("LỖI: " + m); return m; }
        catch (Exception e) { log("LỖI: " + e.Message); return e.Message; }
    }

    // Dòng lệnh: VietHoa.exe /install|/restore [thư mục game] [file nhật ký]
    [STAThread]
    static int Main(string[] a)
    {
        string here = AppDomain.CurrentDomain.BaseDirectory;
        if (a.Length > 0 && (a[0] == "/install" || a[0] == "/restore"))
        {
            StringBuilder sb = new StringBuilder();
            string err = Do(a.Length > 1 ? a[1] : here, a[0] == "/install", delegate(string s) { sb.AppendLine(s); });
            if (a.Length > 2) File.WriteAllText(a[2], sb.ToString(), Encoding.UTF8);
            return err == null ? 0 : 1;
        }
        Application.EnableVisualStyles();
        Application.Run(new MainForm(IsGame(here) ? here : ""));
        return 0;
    }
}
