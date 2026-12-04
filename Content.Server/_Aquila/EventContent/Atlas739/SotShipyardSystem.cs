// Работа выполнена Claude (Anthropic).
// SPDX-FileCopyrightText: 2026 GromPlay739
//
// SPDX-License-Identifier: AGPL-3.0-or-later
//
// Загрузка грида на отдельную карту и стыковка (TryLoadGrid + FTLDock) повторяют подход верфи Frontier Station 14
// (Content.Server/_NF/Shipyard/Systems/ShipyardSystem.cs, лицензия AGPL-3.0,
// https://github.com/new-frontiers-14/frontier-station-14). Остальное (счёт фракции, голосование) написано под SoT.

using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Numerics;
using Content.Server.Administration.Logs;
using Content.Server.Chat.Systems;
using Content.Server.Shuttles; // DockingConfig
using Content.Server.Shuttles.Components; // ShuttleComponent, DockingComponent
using Content.Server.Shuttles.Systems;
using Content.Server.Station.Systems;
using Content.Shared._Aquila.EventContent.Atlas739;
using Content.Shared.Access.Systems;
using Content.Shared.Cargo;
using Content.Shared.Cargo.Components;
using Content.Shared.Chat;
using Content.Shared.Database;
using Content.Shared.GameTicking; // RoundRestartCleanupEvent
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.Popups;
using Content.Shared.Shuttles.Components;
using Robust.Server.GameObjects;
using Robust.Shared.EntitySerialization.Systems;
using Robust.Shared.Map;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Server._Aquila.EventContent.Atlas739;

/// <summary>
///     Верфь SoT: покупка кораблей фракцией за общий счёт, пересоздание и продажа.
///
///     Покупка: корабль грузится на скрытую карту и стыкуется с отдельным шлюзом верфи (SotShipyardDock) своей стороны.
///     Если шлюз занят, покупка запрещена. Лимита на число кораблей нет, но каждому нужен свой ID из пула
///     фракции (ShipIds): он записывается в ShuttleLink песочных часов корабля, поэтому ID не повторяются.
///     Если корабль уничтожен, ничего не возвращается и не пересоздаётся.
///     Продать корабль (за долю цены) можно, где бы он ни был, пока на борту нет живых и он не в бою или прыжке.
///     Пересоздать (за небольшую плату) можно только корабль, стоящий в доке верфи.
///
///     Кто решает: лидер фракции (доступ SotFactionLeader) выполняет действие сразу, остальные запускают голосование
///     (как у песочных часов): нужно большинство живых членов фракции на гриде консоли.
/// </summary>
public sealed class SotShipyardSystem : SharedSotShipyardSystem
{
    [Dependency] private readonly IAdminLogManager _adminLogger = default!;
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly IPrototypeManager _proto = default!;
    [Dependency] private readonly AccessReaderSystem _accessReader = default!;
    [Dependency] private readonly ChatSystem _chat = default!;
    [Dependency] private readonly DockingSystem _docking = default!;
    [Dependency] private readonly MapLoaderSystem _mapLoader = default!;
    [Dependency] private readonly MobStateSystem _mobState = default!;
    [Dependency] private readonly SharedCargoSystem _cargo = default!;
    [Dependency] private readonly SharedMapSystem _map = default!;
    [Dependency] private readonly SharedPopupSystem _popup = default!;
    [Dependency] private readonly ShuttleLinkSystem _links = default!;
    [Dependency] private readonly ShuttleSystem _shuttle = default!;
    [Dependency] private readonly SotRoundSystem _round = default!;
    [Dependency] private readonly SotRuleSystem _rule = default!;
    [Dependency] private readonly StationSystem _station = default!;
    [Dependency] private readonly UserInterfaceSystem _ui = default!;

    private static readonly TimeSpan UpdateInterval = TimeSpan.FromSeconds(0.5);
    private TimeSpan _nextUpdate;

    /// <summary>Скрытая карта, на которой корабль появляется до стыковки.</summary>
    private MapId? _shipyardMap;

    private float _shuttleIndex;

    private readonly List<PendingRecreate> _pending = new();

    /// <summary>Пересоздание идёт в два шага: старый грид удаляется (в конце кадра), и только потом создаётся новый.</summary>
    private sealed class PendingRecreate
    {
        public EntityUid Console;
        public EntityUid OldGrid;
        public string Vessel = string.Empty;
        public string ShipId = string.Empty;
        public SotSide Side;

        /// <summary>Сколько вернуть, если новый корабль не удалось поставить (плата плюс цена корабля).</summary>
        public int Refund;
    }

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<SotShipyardConsoleComponent, BoundUIOpenedEvent>(OnUiOpened);
        SubscribeLocalEvent<SotShipyardConsoleComponent, SotShipyardRequestMessage>(OnRequest);
        SubscribeLocalEvent<SotShipyardConsoleComponent, SotShipyardVoteMessage>(OnVote);
        SubscribeLocalEvent<SotShipyardConsoleComponent, SotShipyardCancelMessage>(OnCancel);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(OnRoundRestart);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        // Второй шаг пересоздания: старый грид уже удалён, место в доке свободно.
        for (var i = _pending.Count - 1; i >= 0; i--)
        {
            var pending = _pending[i];
            if (Exists(pending.OldGrid))
                continue;

            _pending.RemoveAt(i);
            FinishRecreate(pending);
        }

        var now = _timing.CurTime;
        if (now < _nextUpdate)
            return;

        _nextUpdate = now + UpdateInterval;

        var query = EntityQueryEnumerator<SotShipyardConsoleComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            Evaluate(uid, comp);
        }
    }

    private void OnRoundRestart(RoundRestartCleanupEvent ev)
    {
        _pending.Clear();
        _shuttleIndex = 0;

        if (_shipyardMap is { } map && _map.MapExists(map))
            _map.DeleteMap(map);

        _shipyardMap = null;
    }

    #region UI

    private void OnUiOpened(EntityUid uid, SotShipyardConsoleComponent comp, BoundUIOpenedEvent args)
    {
        UpdateUi(uid, comp, force: true);
    }

    private void OnRequest(EntityUid uid, SotShipyardConsoleComponent comp, SotShipyardRequestMessage args)
    {
        var actor = args.Actor;

        // Окно у чужих не откроется, но сообщение могли подделать.
        if (!IsOwnFaction(actor, comp.Side))
        {
            _popup.PopupEntity(Loc.GetString("sot-shipyard-popup-wrong-faction"), uid, actor);
            return;
        }

        if (Validate(uid, comp, args.Action, args.Vessel, args.ShipId) is { } error)
        {
            _popup.PopupEntity(Loc.GetString(error), uid, actor);
            UpdateUi(uid, comp, force: true);
            return;
        }

        if (IsLeader(actor, comp))
        {
            comp.Proposal = null;
            Execute(uid, comp, args.Action, args.Vessel, args.ShipId, actor);
            UpdateUi(uid, comp, force: true);
            return;
        }

        if (comp.Proposal != null)
        {
            _popup.PopupEntity(Loc.GetString("sot-shipyard-popup-proposal-active"), uid, actor);
            return;
        }

        var now = _timing.CurTime;
        comp.Proposal = new SotShipyardProposal
        {
            Action = args.Action,
            Vessel = args.Vessel,
            ShipId = args.ShipId,
            Proposer = actor,
            Created = now,
            Expires = now + comp.ProposalTimeout
        };
        comp.Proposal.Voters.Add(actor);

        Announce(uid, Loc.GetString("sot-shipyard-say-proposal",
            ("name", Name(actor)),
            ("action", DescribeAction(args.Action, args.Vessel, args.ShipId))));

        Evaluate(uid, comp);
    }

    private void OnVote(EntityUid uid, SotShipyardConsoleComponent comp, SotShipyardVoteMessage args)
    {
        var actor = args.Actor;

        if (comp.Proposal is not { } proposal)
        {
            _popup.PopupEntity(Loc.GetString("sot-shipyard-popup-no-proposal"), uid, actor);
            UpdateUi(uid, comp, force: true);
            return;
        }

        if (!GetEligible(uid, comp.Side).Contains(actor))
        {
            _popup.PopupEntity(Loc.GetString("sot-shipyard-popup-cannot-vote"), uid, actor);
            return;
        }

        // Повторное нажатие снимает голос.
        if (!proposal.Voters.Add(actor))
            proposal.Voters.Remove(actor);

        Evaluate(uid, comp);
    }

    private void OnCancel(EntityUid uid, SotShipyardConsoleComponent comp, SotShipyardCancelMessage args)
    {
        if (comp.Proposal is not { } proposal)
            return;

        if (!IsLeader(args.Actor, comp) && args.Actor != proposal.Proposer)
        {
            _popup.PopupEntity(Loc.GetString("sot-shipyard-popup-cannot-cancel"), uid, args.Actor);
            return;
        }

        comp.Proposal = null;
        Announce(uid, Loc.GetString("sot-shipyard-say-proposal-cancelled"));
        UpdateUi(uid, comp, force: true);
    }

    private void UpdateUi(EntityUid uid, SotShipyardConsoleComponent comp, bool force = false)
    {
        var state = BuildState(uid, comp);

        var hash = new HashCode();
        hash.Add(state.HasAccount);
        hash.Add(state.Balance);
        hash.Add(state.Dock);
        foreach (var info in state.Ships)
        {
            hash.Add(info.ShipId);
            hash.Add(info.Docked);
        }

        foreach (var id in state.FreeShipIds)
            hash.Add(id);

        hash.Add(state.ProposalShipId);
        hash.Add(state.Busy);
        hash.Add(state.ProposalAction);
        hash.Add(state.ProposalVessel);
        hash.Add(state.Votes);
        hash.Add(state.Required);
        hash.Add(state.ProposalExpires);
        foreach (var voter in state.Voters)
            hash.Add(voter.Id);

        var hashCode = hash.ToHashCode();
        if (!force && hashCode == comp.LastUiHash)
            return;

        comp.LastUiHash = hashCode;
        _ui.SetUiState(uid, SotShipyardUiKey.Key, state);
    }

    private SotShipyardBuiState BuildState(EntityUid uid, SotShipyardConsoleComponent comp)
    {
        var state = new SotShipyardBuiState
        {
            Side = comp.Side,
            SellRate = comp.SellRate,
            RecreateFeeRate = comp.RecreateFeeRate,
            Busy = IsBusy(comp.Side)
        };

        if (TryGetBank(uid, out var station, out var bank) && _cargo.TryGetAccount((station, bank), comp.Account, out var money))
        {
            state.HasAccount = true;
            state.Balance = money;
        }

        DockingComponent? dock;
        state.Dock = TryGetDock(uid, comp, out _, out dock)
            ? dock.DockedWith == null ? SotShipyardDockStatus.Free : SotShipyardDockStatus.Occupied
            : SotShipyardDockStatus.Missing;

        foreach (var (grid, purchased) in GetShips(comp.Side))
        {
            state.Ships.Add(new SotShipyardShipInfo
            {
                ShipId = purchased.ShipId,
                Vessel = purchased.Vessel.Id,
                Price = purchased.Price,
                Docked = dock != null && IsDockedTo(dock, grid)
            });
        }

        state.Ships.Sort((a, b) => string.CompareOrdinal(a.ShipId, b.ShipId));
        state.FreeShipIds = GetFreeShipIds(comp);

        if (comp.Proposal is { } proposal)
        {
            state.ProposalAction = proposal.Action;
            state.ProposalVessel = proposal.Vessel;
            state.ProposalShipId = proposal.ShipId;
            state.ProposerName = Exists(proposal.Proposer) ? Name(proposal.Proposer) : string.Empty;
            state.Votes = proposal.Voters.Count;
            state.Required = RequiredVotes(GetEligible(uid, comp.Side).Count);
            state.ProposalExpires = proposal.Expires;
            state.ProposalReadyAt = proposal.Created + comp.MinVoteTime;
            foreach (var voter in proposal.Voters)
                state.Voters.Add(GetNetEntity(voter));
        }

        return state;
    }

    #endregion

    #region Голосование

    private static int RequiredVotes(int eligible) => Math.Max(1, eligible / 2 + 1);

    private bool IsLeader(EntityUid actor, SotShipyardConsoleComponent comp)
    {
        return _accessReader.FindAccessTags(actor).Contains(comp.LeaderAccess);
    }

    /// <summary>Живые подключённые члены фракции, стоящие на том же гриде, что и консоль.</summary>
    private List<EntityUid> GetEligible(EntityUid console, SotSide side)
    {
        var result = new List<EntityUid>();
        var grid = Transform(console).GridUid;
        if (grid == null)
            return result;

        var query = EntityQueryEnumerator<SotFactionComponent, ActorComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var faction, out _, out var xform))
        {
            if (faction.Side != side || xform.GridUid != grid || !_mobState.IsAlive(uid))
                continue;

            result.Add(uid);
        }

        return result;
    }

    /// <summary>
    ///     Сгоревшие предложения снимаются, голоса пересчитываются. Большинство должно продержаться
    ///     не меньше MinVoteTime с создания предложения, только потом действие выполняется.
    /// </summary>
    private void Evaluate(EntityUid uid, SotShipyardConsoleComponent comp)
    {
        if (comp.Proposal is { } proposal)
        {
            var now = _timing.CurTime;
            if (now >= proposal.Expires)
            {
                comp.Proposal = null;
                Announce(uid, Loc.GetString("sot-shipyard-say-proposal-expired"));
            }
            else
            {
                var eligible = GetEligible(uid, comp.Side);
                proposal.Voters.RemoveWhere(v => !eligible.Contains(v));

                if (proposal.Voters.Count >= RequiredVotes(eligible.Count)
                    && now >= proposal.Created + comp.MinVoteTime)
                {
                    comp.Proposal = null;
                    Announce(uid, Loc.GetString("sot-shipyard-say-proposal-passed"));

                    // Состояние могло измениться, пока шло голосование, поэтому проверяем заново.
                    if (Validate(uid, comp, proposal.Action, proposal.Vessel, proposal.ShipId) is { } error)
                        Announce(uid, Loc.GetString(error));
                    else
                        Execute(uid, comp, proposal.Action, proposal.Vessel, proposal.ShipId, proposal.Proposer);
                }
            }
        }

        UpdateUi(uid, comp);
    }

    #endregion

    #region Проверки

    /// <summary>Возвращает ключ локализации причины отказа или null, если действие допустимо.</summary>
    private string? Validate(EntityUid console, SotShipyardConsoleComponent comp, SotShipyardAction action, string? vesselId, string? shipId)
    {
        if (IsBusy(comp.Side))
            return "sot-shipyard-error-busy";

        if (!TryGetBank(console, out var station, out var bank)
            || !_cargo.TryGetAccount((station, bank), comp.Account, out var balance))
        {
            return "sot-shipyard-error-no-account";
        }

        if (!TryGetDock(console, comp, out _, out var dock))
            return "sot-shipyard-error-no-dock";

        switch (action)
        {
            case SotShipyardAction.Buy:
            {
                if (vesselId == null
                    || !_proto.TryIndex<SotVesselPrototype>(vesselId, out var vessel)
                    || vessel.Side != comp.Side)
                {
                    return "sot-shipyard-error-no-vessel";
                }

                if (shipId == null || !GetFreeShipIds(comp).Contains(shipId))
                    return "sot-shipyard-error-bad-id";

                if (dock.DockedWith != null)
                    return "sot-shipyard-error-dock-occupied";

                if (balance < vessel.Price)
                    return "sot-shipyard-error-no-funds";

                return null;
            }

            case SotShipyardAction.Sell:
            case SotShipyardAction.Recreate:
            {
                if (shipId == null || !TryGetShip(comp.Side, shipId, out var ship, out var purchased))
                    return "sot-shipyard-error-no-ship";

                if (GetShipBlocker(ship) is { } blocker)
                    return blocker;

                // Продать можно где угодно, а пересоздать только корабль, стоящий в доке верфи.
                if (action == SotShipyardAction.Recreate)
                {
                    if (!IsDockedTo(dock, ship))
                        return "sot-shipyard-error-ship-away";

                    if (!_proto.HasIndex<SotVesselPrototype>(purchased.Vessel))
                        return "sot-shipyard-error-no-vessel";

                    if (balance < RecreateFee(comp, purchased.Price))
                        return "sot-shipyard-error-no-funds";
                }

                return null;
            }
        }

        return null;
    }

    /// <summary>Что мешает продать или пересоздать корабль: живые существа на борту, бой или прыжок.</summary>
    private string? GetShipBlocker(EntityUid ship)
    {
        if (HasComp<FTLComponent>(ship) || _round.IsHeld(ship) || _rule.IsGridInActiveBattle(ship))
            return "sot-shipyard-error-ship-busy";

        var query = EntityQueryEnumerator<MobStateComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var mob, out var xform))
        {
            if (xform.GridUid == ship && !_mobState.IsDead(uid, mob))
                return "sot-shipyard-error-crew-aboard";
        }

        return null;
    }

    private bool IsBusy(SotSide side)
    {
        foreach (var pending in _pending)
        {
            if (pending.Side == side)
                return true;
        }

        return false;
    }

    private static int RecreateFee(SotShipyardConsoleComponent comp, int price)
    {
        return (int) Math.Ceiling(price * comp.RecreateFeeRate);
    }

    #endregion

    #region Действия

    private void Execute(
        EntityUid console,
        SotShipyardConsoleComponent comp,
        SotShipyardAction action,
        string? vesselId,
        string? shipId,
        EntityUid actor)
    {
        if (shipId == null)
            return;

        switch (action)
        {
            case SotShipyardAction.Buy:
                if (vesselId != null && _proto.TryIndex<SotVesselPrototype>(vesselId, out var vessel))
                    Buy(console, comp, vessel, shipId, actor);
                break;
            case SotShipyardAction.Recreate:
                Recreate(console, comp, shipId, actor);
                break;
            case SotShipyardAction.Sell:
                Sell(console, comp, shipId, actor);
                break;
        }
    }

    private void Buy(EntityUid console, SotShipyardConsoleComponent comp, SotVesselPrototype vessel, string shipId, EntityUid actor)
    {
        if (!TryChangeBalance(console, comp, -vessel.Price))
        {
            Announce(console, Loc.GetString("sot-shipyard-error-no-funds"));
            return;
        }

        if (TrySpawnAndDock(console, comp, vessel, shipId, out var error) == null)
        {
            TryChangeBalance(console, comp, vessel.Price);
            Announce(console, Loc.GetString(error!));
            return;
        }

        _adminLogger.Add(LogType.Action, LogImpact.Medium,
            $"{ToPrettyString(actor):player} bought SoT ship {vessel.ID} as {shipId} for {vessel.Price} ({comp.Side})");

        Announce(console, Loc.GetString("sot-shipyard-say-bought",
            ("vessel", Loc.GetString(vessel.Name)),
            ("id", shipId),
            ("price", vessel.Price)));
    }

    private void Sell(EntityUid console, SotShipyardConsoleComponent comp, string shipId, EntityUid actor)
    {
        if (!TryGetShip(comp.Side, shipId, out var ship, out var purchased))
            return;

        var refund = (int) (purchased.Price * comp.SellRate);
        var vessel = purchased.Vessel;

        TryChangeBalance(console, comp, refund);
        QueueDel(ship);

        _adminLogger.Add(LogType.Action, LogImpact.Medium,
            $"{ToPrettyString(actor):player} sold SoT ship {vessel} ({shipId}) for {refund} ({comp.Side})");

        Announce(console, Loc.GetString("sot-shipyard-say-sold", ("id", shipId), ("price", refund)));
    }

    private void Recreate(EntityUid console, SotShipyardConsoleComponent comp, string shipId, EntityUid actor)
    {
        if (!TryGetShip(comp.Side, shipId, out var ship, out var purchased))
            return;

        var fee = RecreateFee(comp, purchased.Price);
        if (!TryChangeBalance(console, comp, -fee))
        {
            Announce(console, Loc.GetString("sot-shipyard-error-no-funds"));
            return;
        }

        _pending.Add(new PendingRecreate
        {
            Console = console,
            OldGrid = ship,
            Vessel = purchased.Vessel.Id,
            ShipId = shipId,
            Side = comp.Side,
            Refund = fee + purchased.Price
        });

        // Грид исчезает в конце кадра, новый создаётся в Update, когда место в доке освободится.
        QueueDel(ship);

        _adminLogger.Add(LogType.Action, LogImpact.Medium,
            $"{ToPrettyString(actor):player} recreated SoT ship {purchased.Vessel} ({shipId}) for {fee} ({comp.Side})");

        Announce(console, Loc.GetString("sot-shipyard-say-recreating", ("id", shipId), ("price", fee)));
    }

    private void FinishRecreate(PendingRecreate pending)
    {
        if (!TryComp<SotShipyardConsoleComponent>(pending.Console, out var comp))
        {
            Log.Error($"SoT: консоль верфи {pending.Console} исчезла во время пересоздания корабля {pending.Vessel}");
            return;
        }

        string? error = null;
        if (_proto.TryIndex<SotVesselPrototype>(pending.Vessel, out var vessel)
            && TrySpawnAndDock(pending.Console, comp, vessel, pending.ShipId, out error) != null)
        {
            Announce(pending.Console, Loc.GetString("sot-shipyard-say-recreated",
                ("vessel", Loc.GetString(vessel.Name)),
                ("id", pending.ShipId)));
        }
        else
        {
            // Старый корабль уже удалён, поэтому возвращаем и плату, и цену корабля.
            TryChangeBalance(pending.Console, comp, pending.Refund);
            Announce(pending.Console, Loc.GetString("sot-shipyard-say-recreate-failed", ("price", pending.Refund)));
            Log.Error($"SoT: не удалось пересоздать корабль {pending.Vessel}: {error}");
        }

        UpdateUi(pending.Console, comp, force: true);
    }

    #endregion

    #region Корабли и док

    /// <summary>
    ///     Грузит корабль на скрытую карту и стыкует его со шлюзом верфи. При неудаче грид удаляется.
    /// </summary>
    /// <returns>Грид корабля или null (тогда в error ключ локализации причины).</returns>
    private EntityUid? TrySpawnAndDock(EntityUid console, SotShipyardConsoleComponent comp, SotVesselPrototype vessel, string shipId, out string? error)
    {
        error = null;

        if (!TryGetDock(console, comp, out var dockUid, out var dock) || Transform(console).GridUid is not { } baseGrid)
        {
            error = "sot-shipyard-error-no-dock";
            return null;
        }

        if (dock.DockedWith != null)
        {
            error = "sot-shipyard-error-dock-occupied";
            return null;
        }

        EnsureShipyardMap();
        if (_shipyardMap is not { } map
            || !_mapLoader.TryLoadGrid(map, vessel.ShuttlePath, out var loaded, offset: new Vector2(500f + _shuttleIndex, 1f)))
        {
            Log.Error($"SoT: не удалось загрузить корабль {vessel.ID} из {vessel.ShuttlePath}");
            error = "sot-shipyard-error-load-failed";
            return null;
        }

        var grid = loaded.Value.Owner;
        _shuttleIndex += loaded.Value.Comp.LocalAABB.Width + 1f;

        if (!HasComp<ShuttleComponent>(grid))
        {
            Log.Error($"SoT: у корабля {vessel.ID} нет компонента Shuttle");
            QueueDel(grid);
            error = "sot-shipyard-error-load-failed";
            return null;
        }

        var shuttleDocks = _docking.GetDocks(grid);
        if (shuttleDocks.Count == 0)
        {
            Log.Error($"SoT: на корабле {vessel.ID} нет ни одного стыковочного шлюза (нужен AirlockShuttle на краю корпуса)");
            QueueDel(grid);
            error = "sot-shipyard-error-ship-no-dock";
            return null;
        }

        // Стыкуем только со шлюзом верфи: пробуем каждый шлюз корабля именно с ним.
        DockingConfig? config = null;
        foreach (var shuttleDock in shuttleDocks)
        {
            config = _docking.GetDockingConfig(grid, baseGrid, shuttleDock.Owner, shuttleDock.Comp, dockUid, dock);
            if (config != null)
                break;
        }

        if (config == null)
        {
            // Движок возвращает null и при закреплённости, и при нехватке места, поэтому пишем всё, что можем проверить.
            var dockXform = Transform(dockUid);
            var shipDocksInfo = string.Join(", ", shuttleDocks.Select(d => $"{ToPrettyString(d.Owner)} закреплён={Transform(d.Owner).Anchored}"));
            Log.Error($"SoT: корабль {vessel.ID} не стыкуется со шлюзом верфи {ToPrettyString(dockUid)} " +
                      $"(закреплён={dockXform.Anchored}, поворот={dockXform.LocalRotation}, занят={dock.Docked}). " +
                      $"Шлюзы корабля: {shipDocksInfo}. Размер корпуса: {loaded.Value.Comp.LocalAABB.Size}. " +
                      "Если все шлюзы закреплены, значит корпус при стыковке задел бы тайлы базы: освободите место по всей ширине и длине корабля.");
            QueueDel(grid);
            error = "sot-shipyard-error-dock-failed";
            return null;
        }

        _shuttle.FTLDock((grid, Transform(grid)), config);

        if (dock.DockedWith == null)
        {
            QueueDel(grid);
            error = "sot-shipyard-error-dock-failed";
            return null;
        }

        // Записываем выбранный ID в песочные часы корабля (ShuttleLink), чтобы бой находил именно этот корабль.
        var linked = false;
        var links = EntityQueryEnumerator<ShuttleLinkComponent, TransformComponent>();
        while (links.MoveNext(out var linkUid, out var link, out var linkXform))
        {
            if (linkUid != grid && linkXform.GridUid != grid)
                continue;

            link.Id = shipId;
            linked = true;
        }

        if (!linked)
            Log.Warning($"SoT: на корабле {vessel.ID} нет ShuttleLink (песочных часов), бой не найдёт его по ID {shipId}");

        var purchased = EnsureComp<SotPurchasedShipComponent>(grid);
        purchased.Side = comp.Side;
        purchased.ShipId = shipId;
        purchased.Vessel = vessel.ID;
        purchased.Price = vessel.Price;

        return grid;
    }

    private void EnsureShipyardMap()
    {
        if (_shipyardMap is { } existing && _map.MapExists(existing))
            return;

        _map.CreateMap(out var map);
        _shipyardMap = map;
        _map.SetPaused(map, false);
    }

    /// <summary>Шлюз верфи своей стороны на том же гриде, что и консоль.</summary>
    private bool TryGetDock(
        EntityUid console,
        SotShipyardConsoleComponent comp,
        out EntityUid dockUid,
        [NotNullWhen(true)] out DockingComponent? dock)
    {
        var grid = Transform(console).GridUid;
        var query = EntityQueryEnumerator<SotShipyardDockComponent, DockingComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var marker, out var docking, out var xform))
        {
            if (marker.Side != comp.Side || grid == null || xform.GridUid != grid)
                continue;

            dockUid = uid;
            dock = docking;
            return true;
        }

        dockUid = default;
        dock = null;
        return false;
    }

    private bool IsDockedTo(DockingComponent dock, EntityUid shipGrid)
    {
        return dock.DockedWith is { } other && Transform(other).GridUid == shipGrid;
    }

    /// <summary>Все существующие купленные корабли фракции (метка SotPurchasedShip).</summary>
    private List<(EntityUid Grid, SotPurchasedShipComponent Ship)> GetShips(SotSide side)
    {
        var result = new List<(EntityUid, SotPurchasedShipComponent)>();
        var query = EntityQueryEnumerator<SotPurchasedShipComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            if (comp.Side != side || TerminatingOrDeleted(uid) || EntityManager.IsQueuedForDeletion(uid))
                continue;

            result.Add((uid, comp));
        }

        return result;
    }

    private bool TryGetShip(SotSide side, string shipId, out EntityUid grid, [NotNullWhen(true)] out SotPurchasedShipComponent? purchased)
    {
        foreach (var (uid, ship) in GetShips(side))
        {
            if (ship.ShipId != shipId)
                continue;

            grid = uid;
            purchased = ship;
            return true;
        }

        grid = default;
        purchased = null;
        return false;
    }

    /// <summary>ID из пула фракции, которые не заняты ни одним кораблём (ни купленным, ни стоящим на карте).</summary>
    private List<string> GetFreeShipIds(SotShipyardConsoleComponent comp)
    {
        var used = new HashSet<string>();
        foreach (var (_, ship) in GetShips(comp.Side))
            used.Add(ship.ShipId);

        var free = new List<string>();
        foreach (var id in comp.ShipIds)
        {
            if (!used.Contains(id) && !_links.TryGetShuttle(id, out _))
                free.Add(id);
        }

        return free;
    }

    #endregion

    #region Счёт

    /// <summary>Станция консоли и её банк. Счёт берётся со станции, на которой стоит консоль верфи.</summary>
    private bool TryGetBank(
        EntityUid console,
        out EntityUid station,
        [NotNullWhen(true)] out StationBankAccountComponent? bank)
    {
        station = default;
        bank = null;

        if (_station.GetOwningStation(console) is not { } owner || !TryComp(owner, out bank))
            return false;

        station = owner;
        return true;
    }

    /// <summary>Меняет баланс счёта фракции (отрицательное значение списывает). false, если нет счёта или денег.</summary>
    private bool TryChangeBalance(EntityUid console, SotShipyardConsoleComponent comp, int delta)
    {
        if (!TryGetBank(console, out var station, out var bank)
            || !_cargo.TryGetAccount((station, bank), comp.Account, out var balance))
        {
            return false;
        }

        if (balance + delta < 0)
            return false;

        return _cargo.TryAdjustBankAccount((station, bank), comp.Account, delta);
    }

    #endregion

    private string DescribeAction(SotShipyardAction action, string? vesselId, string? shipId)
    {
        var id = shipId ?? string.Empty;
        switch (action)
        {
            case SotShipyardAction.Buy when vesselId != null && _proto.TryIndex<SotVesselPrototype>(vesselId, out var vessel):
                return Loc.GetString("sot-shipyard-action-buy", ("vessel", Loc.GetString(vessel.Name)), ("id", id));
            case SotShipyardAction.Recreate:
                return Loc.GetString("sot-shipyard-action-recreate", ("id", id));
            case SotShipyardAction.Sell:
                return Loc.GetString("sot-shipyard-action-sell", ("id", id));
            default:
                return string.Empty;
        }
    }

    /// <summary>Консоль говорит в местный чат (как песочные часы).</summary>
    private void Announce(EntityUid uid, string message)
    {
        _chat.TrySendInGameICMessage(
            uid,
            message,
            InGameICChatType.Speak,
            hideChat: false,
            hideLog: true,
            checkRadioPrefix: false,
            ignoreActionBlocker: true);
    }
}
