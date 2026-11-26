using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.Reflection;
using System.Text;

namespace Digiwise;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        if (args.Contains("--smoke-test"))
        {
            using var script = Assembly.GetExecutingAssembly().GetManifestResourceStream("Tools.ps1");
            using var window = new Optimizer();
            Environment.ExitCode = script is null || !window.VerifyNavigation() ? 1 : 0;
            return;
        }
        Application.Run(new Optimizer());
    }
}

internal sealed record Tool(string Id, string Area, string Name, string Description,
    string? Target = null, string? Confirmation = null, bool Admin = false, string? Input = null, bool Folder = false);

internal static class ToolCatalog
{
    internal static readonly Tool[] All =
    [
        new("system", "Visão geral", "Informações do PC", "Processador, memória, placa gráfica, versão do Windows e espaço livre."),
        new("settings", "Visão geral", "Definições do Windows", "Abre as definições do sistema.", "ms-settings:"),
        new("post-export", "Pós-formatação", "Exportar lista de programas", "Cria uma lista WinGet numa nova pasta com data no ambiente de trabalho.", Confirmation: "Exportar a lista de programas detetados?"),
        new("post-import", "Pós-formatação", "Reinstalar programas", "Lê o ficheiro programas.json da pasta selecionada e reinstala os pacotes disponíveis no catálogo WinGet.", Confirmation: "O WinGet vai instalar os pacotes da lista selecionada. Continuar?", Folder: true),
        new("install", "Programas", "Instalar com WinGet", "Instala um pacote do catálogo WinGet pelo identificador exato.", Confirmation: "O WinGet vai pedir aprovação se o instalador precisar de permissões adicionais.", Input: "ID do pacote, por exemplo 7zip.7zip"),
        new("apps", "Programas", "Programas instalados", "Lista os pacotes identificados pelo WinGet."),
        new("updates", "Programas", "Atualizações disponíveis", "Lista as atualizações disponíveis através do WinGet."),
        new("upgrade", "Programas", "Atualizar um programa", "Atualiza um pacote pelo identificador exato.", Confirmation: "Atualizar o pacote indicado através do WinGet?", Input: "ID do pacote"),
        new("uninstall", "Programas", "Desinstalar um programa", "Executa o desinstalador oficial do pacote indicado.", Confirmation: "Desinstalar o pacote indicado?", Input: "ID do pacote"),
        new("store", "Programas", "Apps do Windows", "Abre a gestão de aplicações instaladas.", "ms-settings:appsfeatures"),
        new("temp", "Otimização", "Analisar ficheiros temporários", "Conta os ficheiros no nível principal da pasta temporária do perfil atual."),
        new("clean", "Otimização", "Limpar ficheiros temporários", "Move para a Reciclagem os ficheiros elegíveis com mais de sete dias.", Confirmation: "Mover os ficheiros temporários elegíveis para a Reciclagem?"),
        new("startup", "Otimização", "Aplicações de arranque", "Abre o painel do Windows para ativar e desativar aplicações de arranque.", "ms-settings:startupapps"),
        new("space", "Otimização", "Utilização do armazenamento", "Abre a análise de espaço por categoria da unidade do Windows.", "ms-settings:storagesense"),
        new("map", "Otimização", "Mapa de uma pasta", "Soma os tamanhos dos ficheiros por subpasta direta, incluindo os ficheiros na raiz.", Folder: true),
        new("duplicates", "Otimização", "Pesquisar duplicados", "Agrupa ficheiros de conteúdo idêntico por tamanho e SHA-256.", Folder: true),
        new("power", "Otimização", "Energia e suspensão", "Abre as opções do sistema para ajustar energia e tempo de suspensão.", "ms-settings:powersleep"),
        new("visual", "Otimização", "Efeitos visuais", "Abre as opções de desempenho para ajustar animações e efeitos.", "SystemPropertiesPerformance.exe"),
        new("disk", "Hardware", "Saúde dos discos", "Lista os discos físicos, o tipo de suporte e o estado reportado pelo Windows."),
        new("optimize", "Hardware", "Otimizar unidades", "Abre a ferramenta do Windows que escolhe a operação adequada a cada SSD ou HDD.", "dfrgui.exe"),
        new("drivers", "Hardware", "Inventário de drivers", "Lista dispositivos e versões dos controladores assinados."),
        new("driverupdate", "Hardware", "Atualizações de drivers", "Abre as atualizações opcionais do Windows Update.", "ms-settings:windowsupdate-optionalupdates"),
        new("battery", "Hardware", "Relatório de bateria", "Gera um relatório HTML no ambiente de trabalho."),
        new("win11", "Hardware", "Requisitos do Windows 11", "Verifica memória, TPM e Arranque Seguro. A lista de CPUs homologadas é validada pela ferramenta oficial.", Confirmation: null, Admin: true),
        new("network", "Diagnóstico", "Ligação à internet", "Mede a latência ICMP quando disponível e testa uma ligação HTTPS à Microsoft."),
        new("cpu", "Diagnóstico", "Benchmark de CPU", "Mede o débito SHA-256 de um único processo, para comparar medições no mesmo PC."),
        new("memory", "Diagnóstico", "Benchmark de cópia na memória", "Mede o débito de cópia em memória com dois blocos de 128 MB."),
        new("devices", "Diagnóstico", "Estado dos periféricos", "Mostra dispositivos presentes e os estados comunicados pelo Windows."),
        new("checkdisk", "Recuperação", "Verificar a unidade do Windows", "Executa CHKDSK em modo de análise online.", Admin: true),
        new("repair", "Recuperação", "Reparar componentes do Windows", "Executa DISM RestoreHealth e depois SFC, se o DISM concluir com sucesso.", Confirmation: "A reparação pode demorar vários minutos. Continuar?", Admin: true),
        new("restore", "Recuperação", "Criar ponto de restauro", "Cria um ponto do sistema quando a Proteção do Sistema está ativa.", Confirmation: "Criar um ponto de restauro agora?", Admin: true),
        new("restoreui", "Recuperação", "Restauro do sistema", "Abre a proteção do sistema e o assistente de restauro.", "SystemPropertiesProtection.exe"),
        new("backup", "Recuperação", "Exportar drivers", "Exporta os drivers de terceiros para uma nova pasta no ambiente de trabalho.", Confirmation: "Exportar os drivers instalados?", Admin: true),
        new("driver-import", "Recuperação", "Reinstalar drivers exportados", "Pede ao Windows para instalar os ficheiros INF assinados e compatíveis da pasta selecionada.", Confirmation: "Adicionar os drivers desta pasta ao catálogo de drivers do Windows? Seleciona apenas uma pasta de confiança.", Admin: true, Folder: true),
        new("time", "Recuperação", "Data e hora", "Abre as definições para acertar o relógio e sincronizar a hora.", "ms-settings:dateandtime"),
        new("recovery", "Recuperação", "Opções de recuperação", "Abre as opções de recuperação e reinstalação do Windows.", "ms-settings:recovery")
    ];
}

internal sealed partial class Optimizer : Form
{
    private async Task Run(Tool tool)
    {
        if (busy) return;
        try
        {
            if (tool.Target is not null)
            {
                var target = tool.Target.StartsWith("ms-settings:", StringComparison.Ordinal) ? tool.Target :
                    Path.Combine(Environment.SystemDirectory, tool.Target);
                Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
                return;
            }

            var input = ToolInput(tool);
            if (input is null) return;
            if (tool.Input is not null && !System.Text.RegularExpressions.Regex.IsMatch(input, @"\A[A-Za-z0-9][A-Za-z0-9._+\-]{0,199}\z"))
            {
                MessageBox.Show(this, "Indica um identificador válido do WinGet.", Text);
                return;
            }

            if (tool.Confirmation is not null && MessageBox.Show(this, tool.Confirmation, tool.Name,
                MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return;

            busy = true;
            SetActivity(true);
            status.Text = $"A executar · {tool.Name}";
            output.Clear();
            if (tool.Id is "map" or "duplicates")
            {
                output.Text = await Task.Run(() => FileAnalysis.Run(input, tool.Id == "duplicates"));
                status.Text = "Operação concluída";
                return;
            }

            var script = ReadScript();
            var encodedInput = Convert.ToBase64String(Encoding.Unicode.GetBytes(input));
            var command = Convert.ToBase64String(Encoding.Unicode.GetBytes(
                $"$task = '{tool.Id}'; $value = [Text.Encoding]::Unicode.GetString([Convert]::FromBase64String('{encodedInput}'));\n{script}"));
            if (command.Length > 31500) throw new InvalidOperationException("O caminho selecionado é demasiado longo para esta operação.");
            var ps = Path.Combine(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe");
            var info = new ProcessStartInfo(ps) { UseShellExecute = tool.Admin, CreateNoWindow = !tool.Admin };
            info.Arguments = "-NoProfile -EncodedCommand " + command;
            if (tool.Admin)
            {
                info.Verb = "runas";
                output.Text = "O resultado é apresentado na janela de administração do Windows.";
                using var process = Process.Start(info) ?? throw new InvalidOperationException("Não foi possível iniciar o comando.");
                await Task.Run(process.WaitForExit);
                status.Text = process.ExitCode == 0 ? "Operação concluída" : $"Falha · código {process.ExitCode}";
            }
            else
            {
                info.RedirectStandardOutput = true;
                info.RedirectStandardError = true;
                info.StandardOutputEncoding = Encoding.UTF8;
                info.StandardErrorEncoding = Encoding.UTF8;
                using var process = Process.Start(info) ?? throw new InvalidOperationException("Não foi possível iniciar o comando.");
                var stdout = process.StandardOutput.ReadToEndAsync();
                var stderr = process.StandardError.ReadToEndAsync();
                await Task.Run(process.WaitForExit);
                output.Text = (await stdout + Environment.NewLine + await stderr).Trim();
                status.Text = process.ExitCode == 0 ? "Operação concluída" : $"Falha · código {process.ExitCode}";
            }
        }
        catch (System.ComponentModel.Win32Exception ex) when (ex.NativeErrorCode == 1223) { status.Text = "Operação cancelada"; }
        catch (Exception ex) { SetActivity(true); status.Text = "Falha"; output.Text = ex.Message; }
        finally { busy = false; }
    }

    private static string ReadScript()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Tools.ps1")
            ?? throw new InvalidOperationException("Ferramentas do Windows indisponíveis.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    private string? ToolInput(Tool tool)
    {
        if (!tool.Folder) return tool.Input is null ? "" : Ask(tool.Input);
        using var folder = new FolderBrowserDialog
        {
            Description = tool.Name,
            ShowNewFolderButton = false
        };
        return folder.ShowDialog(this) == DialogResult.OK ? folder.SelectedPath : null;
    }

    private string? Ask(string label)
    {
        using var dialog = new Form { Text = Text, ClientSize = new Size(462, 128), StartPosition = FormStartPosition.CenterParent,
            BackColor = Background, ForeColor = Color.WhiteSmoke, FormBorderStyle = FormBorderStyle.FixedDialog,
            MinimizeBox = false, MaximizeBox = false, Font = Font };
        var prompt = new Label { Text = label, Location = new Point(16, 12), AutoSize = true };
        var value = new TextBox { Location = new Point(16, 42), Width = 427, AccessibleName = label };
        var ok = new Button { Text = "Continuar", Location = new Point(329, 80), Size = new Size(115, 30),
            FlatStyle = FlatStyle.Flat, ForeColor = Color.WhiteSmoke, DialogResult = DialogResult.OK };
        dialog.Controls.AddRange([prompt, value, ok]);
        dialog.AcceptButton = ok;
        dialog.ActiveControl = value;
        return dialog.ShowDialog(this) == DialogResult.OK ? value.Text.Trim() : null;
    }
}
