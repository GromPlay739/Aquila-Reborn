// Работа выполнена Claude (Anthropic).

using Content.Server.Administration.Managers;
using Content.Server.EUI;
using Content.Shared._Aquila.EventContent.Atlas739.UI;
using Content.Shared.Administration;
using Content.Shared.Eui;

namespace Content.Server._Aquila.EventContent.Atlas739.Systems;

public sealed class SotAdminPanelEui : BaseEui
{
    [Dependency] private readonly IAdminManager _admin = default!;
    [Dependency] private readonly IEntityManager _entity = default!;

    public SotAdminPanelEui()
    {
        IoCManager.InjectDependencies(this);
    }

    public override void Opened()
    {
        _entity.System<SotAdminPanelSystem>().OpenPanels.Add(this);
        StateDirty();
    }

    public override void Closed()
    {
        _entity.System<SotAdminPanelSystem>().OpenPanels.Remove(this);
    }

    public override EuiStateBase GetNewState()
    {
        // Do not send data to someone who has lost admin rights.
        if (!_admin.HasAdminFlag(Player, AdminFlags.Admin))
            return new SotAdminPanelEuiState();

        return _entity.System<SotAdminPanelSystem>().BuildState();
    }

    public override void HandleMessage(EuiMessageBase msg)
    {
        base.HandleMessage(msg);

        if (msg is not SotAdminTeleportMessage teleport)
            return;

        if (!_admin.HasAdminFlag(Player, AdminFlags.Admin))
        {
            Close();
            return;
        }

        if (Player.AttachedEntity is { } user)
            _entity.System<SotAdminPanelSystem>().TeleportToShip(user, teleport.Grid);
    }
}
