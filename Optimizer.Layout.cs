using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Digiwise;

internal sealed partial class Optimizer
{
    private sealed record Section(string Name, params string[] Tools);
    private sealed record Page(string Name, string Glyph, params Section[] Sections);
    private sealed record Shortcut(string Name, string Glyph, string Tool);

    private static readonly Page[] Pages =
    [
        new("Pós-formatação", "\uE896", new Section("Lista de programas", "post-export", "post-import"), new Section("Drivers", "backup", "driver-import")),
        new("Programas", "\uE8FA", new Section("Instalar", "install"), new Section("Atualizar", "updates", "upgrade"), new Section("Gerir", "apps", "uninstall", "store")),
        new("Otimizar", "\uE9D9", new Section("Limpeza", "temp", "clean"), new Section("Arranque e desempenho", "startup", "power", "visual"),
            new Section("Armazenamento", "space", "map", "duplicates")),
        new("O meu PC", "\uE7F4", new Section("Sistema", "system", "win11", "settings"), new Section("Discos", "disk", "optimize"),
            new Section("Drivers e bateria", "drivers", "driverupdate", "battery")),
        new("Diagnósticos", "\uE9D5", new Section("Rede", "network"), new Section("Desempenho", "cpu", "memory"), new Section("Periféricos", "devices")),
        new("Recuperação", "\uE777", new Section("Reparar", "checkdisk", "repair", "time"), new Section("Restauro", "restore", "restoreui", "recovery"),
            new Section("Cópias de segurança", "backup", "driver-import"))
    ];

    private static readonly Shortcut[] Shortcuts =
    [
        new("Analisar temporários", "\uE74D", "temp"),
        new("Gerir o arranque", "\uE768", "startup"),
        new("Ver saúde dos discos", "\uEDA2", "disk"),
        new("Criar ponto de restauro", "\uE72C", "restore")
    ];

    private static readonly Color Background = Color.FromArgb(16, 16, 17);
    private static readonly Color Sidebar = Color.FromArgb(22, 22, 23);
    private static readonly Color Surface = Color.FromArgb(29, 29, 31);
    private static readonly Color Raised = Color.FromArgb(41, 41, 44);
    private static readonly Color Stroke = Color.FromArgb(61, 61, 65);
    private static readonly Color Muted = Color.FromArgb(179, 179, 186);
    private static readonly Color Ink = Color.FromArgb(238, 238, 241);

    private readonly Dictionary<string, DarkButton> navigation = new();
    private readonly Panel work = new() { AutoScroll = true, Dock = DockStyle.Fill, Margin = Padding.Empty };
    private readonly TableLayoutPanel main = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, Margin = Padding.Empty };
    private readonly TableLayoutPanel content = new() { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Dock = DockStyle.Top, ColumnCount = 1 };
    private readonly FlowLayoutPanel tabs = new() { Dock = DockStyle.Fill, Margin = Padding.Empty };
    private readonly TextBox search = new();
    private readonly TextBox output = new();
    private readonly Label location = new();
    private readonly Label heading = new();
    private readonly Label status = new();
    private readonly DarkButton activityButton = new();
    private readonly Dictionary<string, Tool> tools = ToolCatalog.All.ToDictionary(tool => tool.Id);
    private readonly List<string> displayedTools = new();
    private readonly Font headingFont = new("Segoe UI Semibold", 25);
    private readonly Font cardFont = new("Segoe UI Semibold", 13);
    private readonly Font smallFont = new("Segoe UI", 9);
    private readonly Font glyphFont = new("Segoe MDL2 Assets", 15);
    private readonly Font badgeFont = new("Segoe UI Semibold", 9);
    private readonly Font brandFont = new("Segoe UI Semibold", 15);
    private readonly Font outputFont = new("Consolas", 10);
    private Image? brandIcon;
    private string area = "Início";
    private int section;
    private bool busy;
    private bool activityOpen;

    public Optimizer()
    {
        Text = "Digiwise PC Optimizer";
        Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Size = new Size(1190, 800);
        MinimumSize = new Size(780, 540);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Background;
        ForeColor = Ink;
        Font = new Font("Segoe UI", 10);
        AutoScaleMode = AutoScaleMode.Dpi;
        FormClosing += (_, e) =>
        {
            if (!busy) return;
            e.Cancel = true;
            MessageBox.Show(this, "Aguarda pela conclusão da operação em curso.", Text);
        };

        var shell = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, Margin = Padding.Empty };
        shell.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 208));
        shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
        shell.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Controls.Add(shell);
        var top = CreateTopBar();
        shell.Controls.Add(top, 0, 0);
        shell.SetColumnSpan(top, 2);
        shell.Controls.Add(CreateMenu(), 0, 1);

        main.Padding = new Padding(22, 16, 22, 10);
        main.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        main.RowStyles.Add(new RowStyle(SizeType.Absolute, 73));
        main.RowStyles.Add(new RowStyle(SizeType.Absolute, 0));
        main.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        main.RowStyles.Add(new RowStyle(SizeType.Absolute, 43));
        main.RowStyles.Add(new RowStyle(SizeType.Absolute, 0));
        shell.Controls.Add(main, 1, 1);

        var headline = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
        location.Dock = DockStyle.Top;
        location.Height = 19;
        location.ForeColor = Muted;
        location.Font = smallFont;
        heading.Dock = DockStyle.Fill;
        heading.TextAlign = ContentAlignment.MiddleLeft;
        heading.Font = headingFont;
        headline.Controls.Add(heading);
        headline.Controls.Add(location);
        main.Controls.Add(headline, 0, 0);
        tabs.WrapContents = true;
        main.Controls.Add(tabs, 0, 1);
        work.Controls.Add(content);
        main.Controls.Add(work, 0, 2);
        main.Controls.Add(CreateStatusBar(), 0, 3);
        output.Dock = DockStyle.Fill;
        output.Multiline = true;
        output.ReadOnly = true;
        output.ScrollBars = ScrollBars.Both;
        output.WordWrap = false;
        output.BackColor = Sidebar;
        output.ForeColor = Ink;
        output.BorderStyle = BorderStyle.FixedSingle;
        output.AccessibleName = "Resultados da operação";
        output.Font = outputFont;
        main.Controls.Add(output, 0, 4);
        output.Visible = false;
        Redraw();
    }

    private Control CreateTopBar()
    {
        var top = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = Sidebar, ColumnCount = 3,
            RowCount = 1, Margin = Padding.Empty, Padding = new Padding(15, 12, 21, 12) };
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 247));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 123));
        var brand = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
        using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("brand.png"))
        {
            if (stream is not null)
            {
                using var bitmap = Image.FromStream(stream);
                brandIcon = new Bitmap(bitmap);
            }
        }
        var logo = new PictureBox { Image = brandIcon, SizeMode = PictureBoxSizeMode.Zoom, Size = new Size(44, 44), Location = new Point(0, 2) };
        brand.Controls.Add(logo);
        brand.Controls.Add(new Label { Text = "Digiwise", Location = new Point(53, 1), Size = new Size(174, 27), Font = brandFont });
        brand.Controls.Add(new Label { Text = "PC OPTIMIZER", Location = new Point(55, 28), Size = new Size(146, 16), Font = badgeFont, ForeColor = Muted });
        top.Controls.Add(brand, 0, 0);

        var searchBox = new SurfacePanel { Dock = DockStyle.Fill, Margin = new Padding(0, 4, 14, 4), BackColor = Surface, Padding = new Padding(12, 0, 12, 0) };
        var searchRow = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Margin = Padding.Empty };
        searchRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 29));
        searchRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        searchRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 53));
        searchRow.Controls.Add(new Label { Text = "\uE721", Font = glyphFont, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Muted }, 0, 0);
        search.BorderStyle = BorderStyle.None;
        search.BackColor = Surface;
        search.ForeColor = Ink;
        search.Dock = DockStyle.Fill;
        search.Margin = new Padding(0, 9, 0, 0);
        search.AccessibleName = "Pesquisar ferramentas";
        search.HandleCreated += (_, _) => SetCueBanner(search.Handle, 0x1501, new IntPtr(1), "Pesquisar ferramentas");
        search.TextChanged += (_, _) => Redraw();
        searchRow.Controls.Add(search, 1, 0);
        searchRow.Controls.Add(new Label { Text = "Ctrl+F", Font = smallFont, ForeColor = Muted, Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleRight }, 2, 0);
        searchBox.Controls.Add(searchRow);
        top.Controls.Add(searchBox, 1, 0);

        var all = new DarkButton { Text = "Ferramentas", Dock = DockStyle.Fill, Margin = new Padding(0, 4, 0, 4) };
        all.SetTone(Raised);
        all.Click += (_, _) => Navigate("Ferramentas");
        top.Controls.Add(all, 2, 0);
        return top;
    }

    private Control CreateMenu()
    {
        var menu = new FlowLayoutPanel { Dock = DockStyle.Fill, BackColor = Sidebar, Margin = Padding.Empty,
            AutoScroll = true, Padding = new Padding(12, 17, 8, 12), FlowDirection = FlowDirection.TopDown, WrapContents = false };
        MenuItem(menu, "Início", "\uE80F");
        foreach (var page in Pages) MenuItem(menu, page.Name, page.Glyph);
        MenuItem(menu, "Sobre", "\uE946");
        return menu;
    }

    private void MenuItem(FlowLayoutPanel menu, string title, string glyph)
    {
        var button = new DarkButton { Text = title, AccessibleName = title, Size = new Size(178, 42),
            Margin = new Padding(0, 0, 0, 5), TextAlign = ContentAlignment.MiddleLeft };
        button.SetGlyph(glyph, glyphFont);
        navigation.Add(title, button);
        button.Click += (_, _) => Navigate(title);
        menu.Controls.Add(button);
    }

    private Control CreateStatusBar()
    {
        var bar = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty };
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 145));
        status.Text = "Pronto";
        status.Dock = DockStyle.Fill;
        status.ForeColor = Muted;
        status.Font = smallFont;
        status.TextAlign = ContentAlignment.MiddleLeft;
        bar.Controls.Add(status, 0, 0);
        activityButton.Text = "Mostrar atividade";
        activityButton.Dock = DockStyle.Fill;
        activityButton.Margin = new Padding(0, 6, 0, 3);
        activityButton.SetTone(Surface);
        activityButton.Click += (_, _) => SetActivity(!activityOpen);
        bar.Controls.Add(activityButton, 1, 0);
        return bar;
    }

    private void SetActivity(bool expanded)
    {
        activityOpen = expanded;
        output.Visible = expanded;
        main.RowStyles[4].Height = expanded ? 174 : 0;
        activityButton.Text = expanded ? "Ocultar atividade" : "Mostrar atividade";
    }

    private void Navigate(string destination)
    {
        area = destination;
        section = 0;
        if (search.Text.Length == 0) Redraw();
        else search.Clear();
    }

    [DllImport("user32.dll", EntryPoint = "SendMessageW", ExactSpelling = true, CharSet = CharSet.Unicode)]
    private static extern IntPtr SetCueBanner(IntPtr handle, uint message, IntPtr flags, string text);

    protected override bool ProcessCmdKey(ref Message message, Keys keyData)
    {
        if (keyData == (Keys.Control | Keys.F))
        {
            search.Focus();
            search.SelectAll();
            return true;
        }
        if (keyData == Keys.Escape && search.TextLength > 0)
        {
            search.Clear();
            return true;
        }
        return base.ProcessCmdKey(ref message, keyData);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing) return;
        brandIcon?.Dispose();
        headingFont.Dispose();
        cardFont.Dispose();
        smallFont.Dispose();
        glyphFont.Dispose();
        badgeFont.Dispose();
        brandFont.Dispose();
        outputFont.Dispose();
    }

    private void Redraw()
    {
        var query = search.Text.Trim();
        var page = Pages.FirstOrDefault(item => item.Name == area);
        location.Text = query.Length > 0 ? "FERRAMENTAS / PESQUISA" : area == "Início" ? "DIGIWISE / INÍCIO" :
            page is null ? $"DIGIWISE / {area.ToUpperInvariant()}" :
            $"FERRAMENTAS / {page.Name.ToUpperInvariant()} / {page.Sections[section].Name.ToUpperInvariant()}";
        heading.Text = query.Length > 0 ? "Resultados de pesquisa" : area == "Início" ? "Visão geral" : area;
        foreach (var entry in navigation)
            entry.Value.SetSelected(query.Length == 0 && entry.Key == area);

        work.SuspendLayout();
        content.SuspendLayout();
        tabs.SuspendLayout();
        try
        {
            displayedTools.Clear();
            foreach (var child in content.Controls.Cast<Control>().ToArray()) child.Dispose();
            content.RowStyles.Clear();
            content.RowCount = 0;
            foreach (var child in tabs.Controls.Cast<Control>().ToArray()) child.Dispose();
            main.RowStyles[1].Height = page is not null && query.Length == 0 ? 52 : 0;
            work.AutoScrollPosition = Point.Empty;
            if (query.Length > 0)
            {
                var matches = ToolCatalog.All.Where(tool => Matches(tool, query)).ToArray();
                if (matches.Length == 0) AddHeading("Nenhuma ferramenta encontrada");
                else AddGrid(matches);
            }
            else if (page is not null)
            {
                AddTabs(page);
                AddGrid(page.Sections[section].Tools.Select(id => tools[id]));
            }
            else if (area == "Ferramentas")
            {
                var shown = new HashSet<string>();
                foreach (var group in Pages)
                {
                    AddHeading(group.Name);
                    AddGrid(group.Sections.SelectMany(part => part.Tools).Where(shown.Add).Select(id => tools[id]));
                }
            }
            else if (area == "Sobre")
            {
                var version = Assembly.GetExecutingAssembly().GetName().Version?.ToString(3);
                AddRow(Hero("Digiwise PC Optimizer", $"Versão {version} · Windows x64", null));
            }
            else ShowHome();
        }
        finally
        {
            tabs.ResumeLayout(true);
            content.ResumeLayout(true);
            work.ResumeLayout(true);
        }
    }

    private void AddTabs(Page page)
    {
        for (var i = 0; i < page.Sections.Length; i++)
        {
            var index = i;
            var label = page.Sections[i].Name;
            var button = new DarkButton { Text = label, AccessibleName = label,
                Width = TextRenderer.MeasureText(label, Font).Width + 29, Height = 34,
                Margin = new Padding(0, 0, 7, 6) };
            button.SetTone(Surface);
            button.SetSelected(i == section);
            button.Click += (_, _) => { section = index; Redraw(); };
            tabs.Controls.Add(button);
        }
    }

    private void ShowHome()
    {
        AddRow(Hero("Resumo do sistema", "Vê o processador, a memória, a placa gráfica e o espaço disponível.",
            tools["system"]));
        AddHeading("Acesso rápido");
        var grid = NewGrid();
        for (var i = 0; i < Shortcuts.Length; i++)
        {
            var shortcut = Shortcuts[i];
            var button = new DarkButton { Text = shortcut.Name, AccessibleName = shortcut.Name, Height = 52,
                Dock = DockStyle.Fill, Margin = new Padding(0, 0, 9, 9), TextAlign = ContentAlignment.MiddleLeft };
            button.SetTone(Surface);
            button.SetGlyph(shortcut.Glyph, glyphFont);
            button.Click += async (_, _) => await Run(tools[shortcut.Tool]);
            if (i % 2 == 0) grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 61));
            grid.Controls.Add(button, i % 2, i / 2);
        }
        AddRow(grid);
        AddHeading("Áreas de trabalho");
        var areas = NewGrid();
        for (var i = 0; i < Pages.Length; i++)
        {
            var page = Pages[i];
            var button = new DarkButton { Text = page.Name, Height = 50, Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 9, 9), TextAlign = ContentAlignment.MiddleLeft };
            button.SetTone(Surface);
            button.SetGlyph(page.Glyph, glyphFont);
            button.Click += (_, _) => Navigate(page.Name);
            if (i % 2 == 0) areas.RowStyles.Add(new RowStyle(SizeType.Absolute, 59));
            areas.Controls.Add(button, i % 2, i / 2);
        }
        AddRow(areas);
    }

    private bool Matches(Tool tool, string query)
    {
        var index = $"{tool.Name} {tool.Description} {tool.Area} " +
            string.Join(" ", Pages.Where(page => page.Sections.Any(group => group.Tools.Contains(tool.Id))).Select(page => page.Name));
        return CultureInfo.CurrentCulture.CompareInfo.IndexOf(index, query,
            CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;
    }

    private void AddHeading(string title)
    {
        AddRow(new Label { Text = title, Height = 35, Dock = DockStyle.Top, Font = cardFont,
            Margin = new Padding(0, 3, 0, 2), TextAlign = ContentAlignment.MiddleLeft });
    }

    private void AddRow(Control item)
    {
        var row = content.RowCount++;
        content.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        content.Controls.Add(item, 0, row);
    }

    private static TableLayoutPanel NewGrid()
    {
        var grid = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2, Margin = Padding.Empty };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        return grid;
    }

    private void AddGrid(IEnumerable<Tool> entries)
    {
        var grid = NewGrid();
        var i = 0;
        foreach (var tool in entries)
        {
            if (i % 2 == 0) grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 157));
            grid.Controls.Add(CreateToolCard(tool), i % 2, i / 2);
            displayedTools.Add(tool.Id);
            i++;
        }
        AddRow(grid);
    }

    private Control Hero(string title, string description, Tool? tool)
    {
        var hero = new SurfacePanel { Height = 137, Dock = DockStyle.Top, Margin = new Padding(0, 0, 9, 9),
            BackColor = Raised, Padding = new Padding(20, 13, 16, 9) };
        var mark = new PictureBox { Image = brandIcon, SizeMode = PictureBoxSizeMode.Zoom, Dock = DockStyle.Right,
            Width = 120, Margin = Padding.Empty };
        hero.Controls.Add(new Label { Text = description, ForeColor = Muted, Dock = DockStyle.Fill });
        if (tool is not null)
        {
            var actions = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 40 };
            var launch = new DarkButton { Text = "Analisar o PC", Width = 140, Height = 34, Margin = Padding.Empty };
            launch.SetSelected(true);
            launch.Click += async (_, _) => await Run(tool);
            actions.Controls.Add(launch);
            hero.Controls.Add(actions);
        }
        hero.Controls.Add(new Label { Text = title, Font = cardFont, Dock = DockStyle.Top, Height = 32 });
        hero.Controls.Add(mark);
        return hero;
    }

    private Control CreateToolCard(Tool tool)
    {
        var card = new SurfacePanel { Dock = DockStyle.Fill, Height = 148, Margin = new Padding(0, 0, 9, 9),
            Padding = new Padding(14, 11, 13, 10), BackColor = Surface };
        var title = new Label { Text = tool.Name, Font = cardFont, Dock = DockStyle.Top, Height = 32, AutoEllipsis = true };
        var details = new Label { Text = tool.Description, ForeColor = Muted, Dock = DockStyle.Fill, AutoEllipsis = true,
            Font = smallFont };
        var footer = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 33, FlowDirection = FlowDirection.RightToLeft, WrapContents = false };
        var prefix = tool.Target is null ? "Executar" : "Abrir";
        var button = new DarkButton { Text = prefix, AccessibleName = $"{prefix} {tool.Name}", Width = 96, Height = 31, Margin = Padding.Empty };
        button.SetTone(Raised);
        button.Click += async (_, _) => await Run(tool);
        footer.Controls.Add(button);
        if (tool.Admin)
            footer.Controls.Add(new Label { Text = "Admin", ForeColor = Muted, Font = badgeFont, AutoSize = true, Margin = new Padding(0, 8, 10, 0) });
        card.Controls.Add(details);
        card.Controls.Add(footer);
        card.Controls.Add(title);
        return card;
    }

    internal bool VerifyNavigation()
    {
        if (!new HashSet<string>(Pages.SelectMany(page => page.Sections).SelectMany(part => part.Tools)).SetEquals(tools.Keys)
            || Shortcuts.Any(shortcut => !tools.ContainsKey(shortcut.Tool)) || brandIcon is null)
            return false;

        foreach (var page in Pages)
        {
            Navigate(page.Name);
            foreach (var part in page.Sections)
            {
                if (!displayedTools.SequenceEqual(part.Tools)) return false;
                section++;
                if (section < page.Sections.Length) Redraw();
            }
        }
        Navigate("Ferramentas");
        if (!new HashSet<string>(displayedTools).SetEquals(tools.Keys)) return false;
        search.Text = "diagnosticos";
        if (!displayedTools.Contains("cpu")) return false;
        search.Text = "zzzzzz";
        if (displayedTools.Count != 0) return false;
        Navigate("Início");
        SetActivity(true);
        SetActivity(false);
        return heading.Text == "Visão geral" && !activityOpen && main.RowStyles[4].Height == 0;
    }

    private sealed class SurfacePanel : Panel
    {
        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if (ClientSize.Width < 3 || ClientSize.Height < 3) return;
            using var path = RoundedOutline.Create(ClientRectangle, 11);
            var previous = Region;
            Region = new Region(path);
            previous?.Dispose();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (ClientSize.Width < 3 || ClientSize.Height < 3) return;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var pen = new Pen(Stroke);
            using var path = RoundedOutline.Create(Rectangle.Inflate(ClientRectangle, -1, -1), 11);
            e.Graphics.DrawPath(pen, path);
        }
    }

    private sealed class DarkButton : Button
    {
        private Color tone = Sidebar;
        private bool hover;
        private bool selected;
        private string glyph = "";
        private Font? symbolFont;

        internal DarkButton()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            FlatStyle = FlatStyle.Flat;
            ForeColor = Ink;
            Cursor = Cursors.Hand;
        }

        internal void SetTone(Color color) { tone = color; Invalidate(); }
        internal void SetSelected(bool value) { selected = value; Invalidate(); }
        internal void SetGlyph(string value, Font font) { glyph = value; symbolFont = font; Invalidate(); }
        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover = false; Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (ClientSize.Width < 3 || ClientSize.Height < 3) return;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var path = RoundedOutline.Create(Rectangle.Inflate(ClientRectangle, -1, -1), 8);
            using var brush = new SolidBrush(selected ? (hover ? Color.White : Ink) : hover ? Stroke : tone);
            e.Graphics.FillPath(brush, path);
            if (Focused)
            {
                using var pen = new Pen(selected ? Color.Gray : Color.Silver);
                e.Graphics.DrawPath(pen, path);
            }
            var color = selected ? Background : ForeColor;
            var rect = Rectangle.Inflate(ClientRectangle, -10, 0);
            var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
            if (glyph.Length > 0 && symbolFont is not null)
            {
                TextRenderer.DrawText(e.Graphics, glyph, symbolFont, new Rectangle(rect.X, rect.Y, 21, rect.Height),
                    color, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                rect.X += 32;
                rect.Width -= 32;
            }
            TextRenderer.DrawText(e.Graphics, Text, Font, rect, color,
                flags | (TextAlign == ContentAlignment.MiddleLeft ? TextFormatFlags.Left : TextFormatFlags.HorizontalCenter));
        }
    }

    private static class RoundedOutline
    {
        internal static GraphicsPath Create(Rectangle bounds, int radius)
        {
            var path = new GraphicsPath();
            var diameter = Math.Max(1, Math.Min(radius * 2, Math.Min(bounds.Width, bounds.Height)));
            path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
            path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
            path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
