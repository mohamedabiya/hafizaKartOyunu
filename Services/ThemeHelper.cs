namespace HafizaOyunu;

/// <summary>Formlara seçili temayı uygular ve ortak buton/etiket stillerini sağlar.</summary>
public static class ThemeHelper
{
    public static void Apply(Control root, AppTheme t)
    {
        root.BackColor = t.Back;
        root.ForeColor = t.Text;
        foreach (Control c in root.Controls) ApplyChild(c, t);
    }

    static void ApplyChild(Control c, AppTheme t)
    {
        switch (c)
        {
            case Button b:
                StyleButton(b, t);
                break;
            case MenuStrip or DataGridView or TabControl or TextBox or ComboBox or NumericUpDown:
                break;
            case Label l:
                l.ForeColor = t.Text;
                break;
            case Panel or TableLayoutPanel or FlowLayoutPanel or GroupBox:
                c.BackColor = t.Panel;
                c.ForeColor = t.Text;
                break;
        }
        foreach (Control child in c.Controls) ApplyChild(child, t);
    }

    public static void StyleButton(Button b, AppTheme t, bool accent = false)
    {
        b.FlatStyle = FlatStyle.Flat;
        b.FlatAppearance.BorderSize = 0;
        b.Cursor = Cursors.Hand;
        b.BackColor = accent ? t.Accent : t.CardBack;
        b.ForeColor = accent ? Color.FromArgb(30, 30, 30) : Color.White;
        b.FlatAppearance.MouseOverBackColor = ControlPaint.Light(b.BackColor, 0.25f);
        b.FlatAppearance.MouseDownBackColor = ControlPaint.Dark(b.BackColor, 0.1f);
    }
}
