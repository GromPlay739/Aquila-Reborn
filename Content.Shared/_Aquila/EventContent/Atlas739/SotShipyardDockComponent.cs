// Работа выполнена Claude (Anthropic).
// SPDX-FileCopyrightText: 2026 GromPlay739
//
// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Shared._Aquila.EventContent.Atlas739;

/// <summary>
///     Маркер стыковочного шлюза верфи (вешается на шлюз с компонентом Docking, см. SotShipyardDockAthena/Reapers).
///     Купленные корабли стыкуются ТОЛЬКО к такому шлюзу своей стороны на том же гриде, что и консоль верфи.
///     Один шлюз верфи на сторону на грид: если их несколько, берётся первый найденный.
/// </summary>
[RegisterComponent]
public sealed partial class SotShipyardDockComponent : Component
{
    [DataField(required: true)]
    public SotSide Side;
}
