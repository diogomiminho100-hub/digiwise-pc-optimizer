# Digiwise PC Optimizer

Aplicação de manutenção e diagnóstico para Windows, em português de Portugal, com interface a preto e cinzento e um monograma em azul metálico.

A janela inicial reúne o resumo do sistema e os atalhos de manutenção. As ferramentas estão organizadas por área e separador. A pesquisa global (Ctrl+F) encontra ferramentas de qualquer área. O painel de atividade abre quando uma operação é executada e pode ser recolhido.

A versão **0.2.1 Preview** destina-se a Windows 10 versão 22H2 ou posterior e Windows 11 de 64 bits. Consulta [Releases](../../releases) para obter a versão disponível. A aplicação usa o .NET Framework 4.8 incluído nas versões do Windows suportadas. Os binários desta versão preliminar não têm assinatura Authenticode.

| Área | Funcionalidades |
| --- | --- |
| Visão geral | CPU, RAM, GPU, versão do Windows, espaço livre |
| Pós-formatação | Exportação do catálogo do PC e reinstalação via WinGet |
| Programas | Consulta, instalação, atualização e desinstalação de pacotes via WinGet |
| Otimização | Análise e limpeza de ficheiros temporários do perfil, arranque, armazenamento, mapa por pasta, duplicados, energia e efeitos visuais |
| Hardware | Saúde dos discos, ferramenta nativa de otimização de unidades, drivers, relatório de bateria e verificação parcial dos requisitos do Windows 11 |
| Diagnóstico | Teste de latência e HTTPS, benchmark de CPU e cópia em memória, estado dos periféricos |
| Recuperação | CHKDSK, DISM e SFC, pontos de restauro, exportação e reinstalação de drivers e definições nativas de recuperação |

A limpeza considera ficheiros na raiz da pasta temporária do utilizador, com mais de sete dias. As alterações são solicitadas uma a uma. O Windows só pede elevação nas ferramentas que dela precisam. O WinGet depende do Instalador de Aplicações da Microsoft.

A pré-visualização cobre as funções listadas. O benchmark de GPU e armazenamento, o teste de capacidade real de dispositivos USB, a reposição de alterações em lote e o assistente completo de pós-formatação estão por implementar.

## Validação da edição pessoal Digi

Em 26 de novembro de 2026, o teste em Windows Server 2025 no GitHub Actions confirmou a correspondência do SHA-256 do executável entregue e a abertura da janela Digi. A cópia está reservada a uso pessoal.

## Compilar

Em Windows x64 com o SDK .NET 10 e o Inno Setup 6:

```powershell
dotnet publish Digiwise.csproj -c Release -o publish
iscc installer.iss
```

A compilação coloca o executável portátil em `publish` e o instalador em `dist`. O fluxo de integração contínua verifica a sintaxe PowerShell, executa um teste de arranque, instala o programa num ambiente de teste e publica os ficheiros da versão preliminar.
