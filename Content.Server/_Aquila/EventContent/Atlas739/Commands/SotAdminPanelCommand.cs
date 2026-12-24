// Работа выполнена Claude (Anthropic).

using Content.Server._Aquila.EventContent.Atlas739.Systems;
using Content.Server.Administration;
using Content.Server.EUI;
using Content.Shared.Administration;
using Robust.Shared.Console;

namespace Content.Server._Aquila.EventContent.Atlas739.Commands;

/// <summary>sotadminpanel</summary>
[AdminCommand(AdminFlags.Admin)]
public sealed class SotAdminPanelCommand : LocalizedEntityCommands
{
    [Dependency] private readonly EuiManager _eui = default!;

    public override string Command => "sotadminpanel";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (shell.Player is not { } player)
        {
            shell.WriteError(Loc.GetString("shell-cannot-run-command-from-server"));
            return;
        }

        _eui.OpenEui(new SotAdminPanelEui(), player);
    }
}
