// Работа выполнена Claude (Anthropic).

using Content.Server._Aquila.EventContent.Atlas739.Types;
using Content.Server.GameTicking;
using Content.Server.Station.Systems;
using Content.Shared._Aquila.EventContent.Atlas739.Components;
using Content.Shared._Aquila.EventContent.Atlas739.Types;
using Content.Shared._Aquila.EventContent.Atlas739.UI;
using Content.Shared.Cargo;
using Content.Shared.Cargo.Components;
using Content.Shared.Mind;
using Robust.Shared.Map.Components;
using Robust.Shared.Map;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Server._Aquila.EventContent.Atlas739.Systems;

/// <summary>
///     Данные и действия админ-панели SoT (команда sotadminpanel). Раз в секунду обновляет открытые окна.
/// </summary>
public sealed class SotAdminPanelSystem : EntitySystem
{
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly IPrototypeManager _proto = default!;
    [Dependency] private readonly GameTicker _ticker = default!;
    [Dependency] private readonly StationSystem _station = default!;
    [Dependency] private readonly SharedCargoSystem _cargo = default!;
    [Dependency] private readonly SharedMindSystem _mind = default!;
    [Dependency] private readonly SharedTransformSystem _transform = default!;
    [Dependency] private readonly ShuttleLinkSystem _links = default!;
    [Dependency] private readonly SotRuleSystem _rule = default!;
    [Dependency] private readonly SotRoundSystem _round = default!;

    private static readonly TimeSpan UpdateInterval = TimeSpan.FromSeconds(1);
    private TimeSpan _nextUpdate;

    public readonly HashSet<SotAdminPanelEui> OpenPanels = new();

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        // RealTime: the panel keeps updating while the game is paused.
        if (OpenPanels.Count == 0 || _timing.RealTime < _nextUpdate)
            return;

        _nextUpdate = _timing.RealTime + UpdateInterval;

        foreach (var panel in OpenPanels)
        {
            panel.StateDirty();
        }
    }

    public SotAdminPanelEuiState BuildState()
    {
        var state = new SotAdminPanelEuiState();

        if (!_rule.TryGetBattles(out var battles))
            return state;

        state.Active = true;
        state.RoundDuration = _ticker.RoundDuration();
        state.BattleCount = battles.Count;
        state.AthenaBalance = GetBalance(SotSide.Athena);
        state.ReapersBalance = GetBalance(SotSide.Reapers);
        state.AthenaPlayers = CountPlayers(SotSide.Athena);
        state.ReapersPlayers = CountPlayers(SotSide.Reapers);

        foreach (var battle in battles)
        {
            var active = battle.Status == SotBattleStatus.Active;
            var end = active ? state.RoundDuration : battle.EndTime;

            state.Battles.Add(new SotAdminBattleInfo(
                battle.Number,
                battle.IdA,
                battle.SideA,
                battle.IdB,
                battle.SideB,
                active,
                battle.Status == SotBattleStatus.Interrupted,
                battle.WinnerSide,
                battle.WinnerId,
                end - battle.StartTime));
        }

        state.Ships = GetShips();
        return state;
    }

    /// <summary>Телепортирует сущность игрока в центр корабля из списка панели.</summary>
    public void TeleportToShip(EntityUid user, NetEntity netGrid)
    {
        if (!_rule.TryGetBattles(out _)
            || !TryGetEntity(netGrid, out var grid)
            || !TryComp<MapGridComponent>(grid, out var mapGrid)
            || !GetShips().Exists(ship => ship.Grid == netGrid))
        {
            return;
        }

        _transform.SetCoordinates(user, new EntityCoordinates(grid.Value, mapGrid.LocalAABB.Center));
    }

    /// <summary>Корабли с песочными часами (в том числе стоящие на карте) и купленные на верфи без часов.</summary>
    private List<SotAdminShipInfo> GetShips()
    {
        var ships = new List<SotAdminShipInfo>();
        var grids = new HashSet<EntityUid>();

        var hourglasses = EntityQueryEnumerator<SotHourglassComponent, ShuttleLinkComponent>();
        while (hourglasses.MoveNext(out _, out var hourglass, out var link))
        {
            if (!_links.TryGetShuttle(link.Id, out var grid) || !grids.Add(grid))
                continue;

            ships.Add(ShipInfo(grid, link.Id, hourglass.Side));
        }

        var purchased = EntityQueryEnumerator<SotPurchasedShipComponent>();
        while (purchased.MoveNext(out var grid, out var ship))
        {
            if (grids.Add(grid))
                ships.Add(ShipInfo(grid, ship.ShipId, ship.Side));
        }

        ships.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
        return ships;
    }

    private SotAdminShipInfo ShipInfo(EntityUid grid, string id, SotSide side)
    {
        string? vessel = null;
        if (TryComp<SotPurchasedShipComponent>(grid, out var purchased)
            && _proto.TryIndex(purchased.Vessel, out var prototype))
        {
            vessel = Loc.GetString(prototype.Name);
        }

        var status = _rule.IsInActiveBattle(id)
            ? SotAdminShipStatus.InBattle
            : _round.IsHeld(grid)
                ? SotAdminShipStatus.Prepared
                : SotAdminShipStatus.Idle;

        return new SotAdminShipInfo(GetNetEntity(grid), id, side, vessel, status);
    }

    /// <summary>Счёт фракции на станциях с консолями верфи, а если таких нет, то с консолями закупок.</summary>
    private int? GetBalance(SotSide side)
    {
        var accounts = new HashSet<(EntityUid Station, string Account)>();

        var shipyards = EntityQueryEnumerator<SotShipyardConsoleComponent>();
        while (shipyards.MoveNext(out var uid, out var console))
        {
            if (console.Side == side && _station.GetOwningStation(uid) is { } station)
                accounts.Add((station, console.Account));
        }

        if (accounts.Count == 0)
        {
            var shops = EntityQueryEnumerator<SotShopConsoleComponent, CargoOrderConsoleComponent>();
            while (shops.MoveNext(out var uid, out var shop, out var console))
            {
                if (shop.Side == side && _station.GetOwningStation(uid) is { } station)
                    accounts.Add((station, console.Account));
            }
        }

        int? total = null;
        foreach (var (station, account) in accounts)
        {
            if (TryComp<StationBankAccountComponent>(station, out var bank)
                && _cargo.TryGetAccount((station, bank), account, out var money))
            {
                total = (total ?? 0) + money;
            }
        }

        return total;
    }

    /// <summary>Игроки фракции: те же, кому пришла бы выплата (SotFaction и разум с игроком).</summary>
    private int CountPlayers(SotSide side)
    {
        var users = new HashSet<NetUserId>();
        var query = EntityQueryEnumerator<SotFactionComponent>();
        while (query.MoveNext(out var uid, out var faction))
        {
            if (faction.Side == side
                && _mind.TryGetMind(uid, out _, out var mind)
                && mind.UserId is { } user)
            {
                users.Add(user);
            }
        }

        return users.Count;
    }
}
