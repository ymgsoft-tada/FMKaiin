// SLabel の検証用（FMKaiin のプロジェクトには含めない。実行は Test/run.sh）
// 文字列に合わせて幅を決める AutoWidth を確かめる（幅だけが変わり、高さと左端は変わらないこと、入力必須の印の分も含むこと、など）。
// 高さを決める AutoHeight も確かめる（高さだけが変わり、幅と上端は変わらないこと、AutoWidth と一緒に使えること、など）。
using System;
using System.ComponentModel;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using ComponentSUI;

internal static class LabelHarness
{
    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")]
    private static extern bool SetProcessDPIAware();

    /// <summary>SLabel が文字列の幅を測るときと同じ指定。</summary>
    private const TextFormatFlags MeasureFlags = TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;

    private static int _failed;

    [STAThread]
    private static int Main()
    {
        SetProcessDPIAware();
        Console.OutputEncoding = new System.Text.UTF8Encoding(false);
        Application.EnableVisualStyles();

        IntPtr previous = GetForegroundWindow();
        try
        {
            Tests();
        }
        finally
        {
            if (previous != IntPtr.Zero) SetForegroundWindow(previous);
        }
        Console.WriteLine(_failed == 0 ? "ALL PASSED" : ("FAILED: " + _failed));
        return _failed;
    }

    private static void Check(string name, object actual, object expected)
    {
        bool ok = Equals(actual == null ? null : actual.ToString(), expected == null ? null : expected.ToString());
        if (!ok) _failed++;
        Console.WriteLine((ok ? "ok   " : "NG   ") + name + " => [" + actual + "]" + (ok ? "" : " expected [" + expected + "]"));
    }

    private static int TextWidth(string text, Font font)
    {
        return TextRenderer.MeasureText(text, font, new Size(int.MaxValue, int.MaxValue), MeasureFlags).Width;
    }

    /// <summary>入力必須の印の色（赤）に近い画素が、右端から何列目までにあるか（無ければ -1）。</summary>
    private static int RightmostMarkColumn(SLabel label)
    {
        using (var bitmap = new Bitmap(label.Width, label.Height))
        {
            // 画像の解像度を画面に合わせる（既定の 96 DPI のままだと、文字が画面より小さく描かれ、位置がずれる）
            using (Graphics screen = label.CreateGraphics()) bitmap.SetResolution(screen.DpiX, screen.DpiY);
            label.DrawToBitmap(bitmap, new Rectangle(0, 0, label.Width, label.Height));
            for (int x = bitmap.Width - 1; x >= 0; x--)
            {
                for (int y = 0; y < bitmap.Height; y++)
                {
                    Color c = bitmap.GetPixel(x, y);
                    if (c.R - c.G > 80 && c.R - c.B > 80) return bitmap.Width - 1 - x;
                }
            }
            return -1;
        }
    }

    private static void Tests()
    {
        using (var form = new Form())
        {
            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(-2000, -2000);
            form.Size = new Size(600, 300);
            form.ShowInTaskbar = false;

            var font = new Font("BIZ UDPゴシック", 10.5f);
            var label = new SLabel { Text = "訂正", Font = font, Location = new Point(20, 30), Size = new Size(200, 24), Padding = new Padding(12, 5, 12, 5) };
            form.Controls.Add(label);
            form.Show();
            Application.DoEvents();

            // ---- 既定 ----
            Check("default AutoWidth", label.AutoWidth, false);
            Check("default not serialized", TypeDescriptor.GetProperties(label)["AutoWidth"].ShouldSerializeValue(label), false);
            label.Text = "コピー追加";
            Check("AutoWidth=false keeps width", label.Width, 200);

            // ---- AutoWidth にすると、幅が文字列 + 左右の Padding になる。高さと左端は変わらない ----
            label.AutoWidth = true;
            Check("serialized when true", TypeDescriptor.GetProperties(label)["AutoWidth"].ShouldSerializeValue(label), true);
            Check("width = text + padding", label.Width, TextWidth("コピー追加", font) + 24);
            Check("height kept", label.Height, 24);
            Check("left kept", label.Left, 20);

            // ---- 文字列を変えると合わせ直す ----
            label.Text = "訂正";
            Check("text changed", label.Width, TextWidth("訂正", font) + 24);
            label.Text = "";
            Check("empty text = padding only", label.Width, 24);
            label.Text = "訂正";

            // ---- Padding を変えると合わせ直す ----
            label.Padding = new Padding(4, 5, 6, 5);
            Check("padding changed", label.Width, TextWidth("訂正", font) + 10);
            label.Padding = new Padding(12, 5, 12, 5);

            // ---- フォントを変えると合わせ直す ----
            var bigFont = new Font("BIZ UDPゴシック", 16f);
            label.Font = bigFont;
            Check("font changed", label.Width, TextWidth("訂正", bigFont) + 24);
            Check("font changed keeps height", label.Height, 24);
            label.Font = font;

            // ---- 入力必須の印の分も幅に入り、印が省略されずに描かれる ----
            int plain = label.Width;
            label.Required = true;
            Check("required is wider", label.Width > plain, true);
            label.BackColor = Color.White;
            int markColumn = RightmostMarkColumn(label);
            // 印は、測った幅の左端から描くので、右の Padding との間に少しすき間が空く。印が描かれていて、右の Padding より内側にあることを確かめる
            Check("required mark drawn inside", markColumn >= label.Padding.Right, true);
            label.Required = false;
            Check("required off", label.Width, plain);

            // ---- ほかから幅を設定しても、文字列に合わせた幅に戻る ----
            label.Width = 500;
            Check("width set is replaced", label.Width, plain);
            label.Size = new Size(10, 30);
            Check("size set: width replaced", label.Width, plain);
            Check("size set: height applied", label.Height, 30);

            // ---- 拡大（表示倍率に合わせた拡大など）でも、幅は文字列に合わせたまま。高さは拡大される ----
            label.Scale(new SizeF(2f, 2f));
            // 拡大で Padding も大きくなる場合があるので、拡大後の Padding で比べる
            Check("scale keeps preferred width", label.Width, TextWidth("訂正", font) + label.Padding.Horizontal);
            Check("scale changes height", label.Height, 60);

            // ---- false に戻すと、その時点の幅のまま、自由に変えられる ----
            label.AutoWidth = false;
            label.Width = 300;
            Check("AutoWidth=false then width set", label.Width, 300);

            AutoHeightTests(form, font, bigFont);

            form.Close();
        }
    }

    private static int TextHeight(string text, Font font)
    {
        return TextRenderer.MeasureText(text, font, new Size(int.MaxValue, int.MaxValue), MeasureFlags).Height;
    }

    /// <summary>AutoHeight を確かめる（高さだけが変わり、幅と上端は変わらないこと、AutoWidth と一緒に使えること、など）。</summary>
    private static void AutoHeightTests(Form form, Font font, Font bigFont)
    {
        var label = new SLabel { Text = "訂正", Font = font, Location = new Point(20, 100), Size = new Size(200, 40), Padding = new Padding(12, 5, 12, 5) };
        form.Controls.Add(label);
        Application.DoEvents();

        // ---- 既定 ----
        Check("[H] default AutoHeight", label.AutoHeight, false);
        Check("[H] default not serialized", TypeDescriptor.GetProperties(label)["AutoHeight"].ShouldSerializeValue(label), false);

        // ---- AutoHeight にすると、高さが文字 + 上下の Padding になる。幅と上端は変わらない ----
        label.AutoHeight = true;
        Check("[H] serialized when true", TypeDescriptor.GetProperties(label)["AutoHeight"].ShouldSerializeValue(label), true);
        Check("[H] height = text + padding", label.Height, TextHeight("訂正", font) + 10);
        Check("[H] width kept", label.Width, 200);
        Check("[H] top kept", label.Top, 100);

        // ---- 文字列が空でも、1 文字分の高さは残る ----
        label.Text = "";
        Check("[H] empty text keeps one line", label.Height, TextHeight("あ", font) + 10);
        label.Text = "訂正";

        // ---- Padding・フォントを変えると合わせ直す ----
        label.Padding = new Padding(12, 2, 12, 8);
        Check("[H] padding changed", label.Height, TextHeight("訂正", font) + 10);
        label.Padding = new Padding(12, 1, 12, 1);
        Check("[H] padding smaller", label.Height, TextHeight("訂正", font) + 2);
        label.Padding = new Padding(12, 5, 12, 5);
        label.Font = bigFont;
        Check("[H] font changed", label.Height, TextHeight("訂正", bigFont) + 10);
        Check("[H] font changed keeps width", label.Width, 200);
        label.Font = font;
        Check("[H] font back", label.Height, TextHeight("訂正", font) + 10);

        // ---- ほかから高さを設定しても、文字に合わせた高さに戻る。幅は設定どおり ----
        int preferred = label.Height;
        label.Height = 80;
        Check("[H] height set is replaced", label.Height, preferred);
        label.Size = new Size(150, 5);
        Check("[H] size set: height replaced", label.Height, preferred);
        Check("[H] size set: width applied", label.Width, 150);

        // ---- 拡大でも、高さは文字に合わせたまま。幅は拡大される ----
        label.Scale(new SizeF(2f, 2f));
        Check("[H] scale keeps preferred height", label.Height, TextHeight("訂正", font) + label.Padding.Vertical);
        Check("[H] scale changes width", label.Width, 300);
        label.Padding = new Padding(12, 5, 12, 5);

        // ---- AutoWidth と両方 true にすると、幅も高さも文字に合わせる ----
        label.AutoWidth = true;
        Check("[H] both: width", label.Width, TextWidth("訂正", font) + 24);
        Check("[H] both: height", label.Height, TextHeight("訂正", font) + 10);
        label.Text = "コピー追加";
        Check("[H] both: text changed width", label.Width, TextWidth("コピー追加", font) + 24);
        Check("[H] both: text changed height", label.Height, TextHeight("コピー追加", font) + 10);
        label.Size = new Size(10, 10);
        Check("[H] both: size set replaced", label.Size, new Size(TextWidth("コピー追加", font) + 24, TextHeight("コピー追加", font) + 10));

        // ---- false に戻すと、その時点の高さのまま、自由に変えられる ----
        label.AutoWidth = false;
        label.AutoHeight = false;
        label.Height = 50;
        Check("[H] AutoHeight=false then height set", label.Height, 50);
    }
}
