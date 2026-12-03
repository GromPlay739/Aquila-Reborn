// Работа выполнена Claude (Anthropic).
// SPDX-FileCopyrightText: 2026 GromPlay739
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Popups;
using Content.Shared.UserInterface;

namespace Content.Shared._Aquila.EventContent.Atlas739;

/// <summary>
///     Общая часть верфи SoT: консоль открывается только игроками своей фракции
///     (работает и на клиенте, и на сервере, как у песочных часов).
///     Вся логика покупки лежит в серверной SotShipyardSystem.
/// </summary>
public abstract class SharedSotShipyardSystem : EntitySystem
{
    [Dependency] private readonly SharedPopupSystem _popup = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<SotShipyardConsoleComponent, ActivatableUIOpenAttemptEvent>(OnOpenAttempt);
    }

    /// <summary>true, если у игрока есть SotFaction и она совпадает со стороной.</summary>
    public bool IsOwnFaction(EntityUid user, SotSide side)
    {
        return TryComp<SotFactionComponent>(user, out var faction) && faction.Side == side;
    }

    private void OnOpenAttempt(EntityUid uid, SotShipyardConsoleComponent comp, ActivatableUIOpenAttemptEvent args)
    {
        if (args.Cancelled || IsOwnFaction(args.User, comp.Side))
            return;

        args.Cancel();

        if (args.Silent)
            return;

        _popup.PopupClient(Loc.GetString("sot-shipyard-popup-wrong-faction"), uid, args.User);
    }
}
