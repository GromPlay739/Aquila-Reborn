// Работа выполнена Claude (Anthropic).

using Content.Client.Eui;
using Content.Shared._Aquila.EventContent.Atlas739.UI;
using Content.Shared.Eui;

namespace Content.Client._Aquila.EventContent.Atlas739.UI;

public sealed class SotAdminPanelEui : BaseEui
{
    private readonly SotAdminPanelWindow _window = new();

    public SotAdminPanelEui()
    {
        _window.OnClose += () => SendMessage(new CloseEuiMessage());
        _window.OnTeleport += grid => SendMessage(new SotAdminTeleportMessage { Grid = grid });
    }

    public override void Opened()
    {
        _window.OpenCentered();
    }

    public override void Closed()
    {
        _window.Close();
    }

    public override void HandleState(EuiStateBase state)
    {
        if (state is SotAdminPanelEuiState panel)
            _window.UpdateState(panel);
    }
}
