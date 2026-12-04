// Работа выполнена Claude (Anthropic).
// SPDX-FileCopyrightText: 2026 GromPlay739
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.Prototypes;

namespace Content.Shared._Aquila.EventContent.Atlas739;

/// <summary>
///     Метка на гриде корабля, купленного на верфи. Выдаётся сервером при покупке, а не задаётся в YAML.
///     По ней верфь находит корабль своей стороны (продажа, пересоздание, запрет второй покупки).
///     Если корабль уничтожен, грид удаляется вместе с меткой, и верфь ничего не возвращает.
/// </summary>
[RegisterComponent, Access(typeof(SharedSotShipyardSystem))]
public sealed partial class SotPurchasedShipComponent : Component
{
    [ViewVariables]
    public SotSide Side;

    /// <summary>ID корабля (он же ID песочных часов, ShuttleLink), выбранный при покупке. Уникален.</summary>
    [ViewVariables]
    public string ShipId = string.Empty;

    [ViewVariables]
    public ProtoId<SotVesselPrototype> Vessel;

    /// <summary>Сколько кредитов заплачено (от этой суммы считаются продажа и пересоздание).</summary>
    [ViewVariables]
    public int Price;
}
