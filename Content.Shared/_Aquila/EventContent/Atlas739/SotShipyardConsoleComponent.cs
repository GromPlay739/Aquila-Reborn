// Работа выполнена Claude (Anthropic).
// SPDX-FileCopyrightText: 2026 GromPlay739
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Access;
using Content.Shared.Cargo.Prototypes;
using Robust.Shared.Prototypes;

namespace Content.Shared._Aquila.EventContent.Atlas739;

/// <summary>
///     Консоль верфи SoT: покупка кораблей фракции с её общего счёта, пересоздание и продажа.
///     Счёт берётся со станции, на которой стоит консоль (тот же счёт, что у консоли закупок: SotAthenaCargo / SotReapersCargo).
/// </summary>
[RegisterComponent, Access(typeof(SharedSotShipyardSystem))]
public sealed partial class SotShipyardConsoleComponent : Component
{
    [DataField(required: true)]
    public SotSide Side;

    /// <summary>Общий счёт фракции, с которого платит верфь.</summary>
    [DataField(required: true)]
    public ProtoId<CargoAccountPrototype> Account;

    /// <summary>Доступ лидера: его действия выполняются сразу, без голосования.</summary>
    [DataField]
    public ProtoId<AccessLevelPrototype> LeaderAccess = "SotFactionLeader";

    /// <summary>Какую долю цены возвращает продажа корабля (по умолчанию 2/3).</summary>
    [DataField]
    public float SellRate = 0.6667f;

    /// <summary>Какую долю цены стоит пересоздание корабля (небольшая плата).</summary>
    [DataField]
    public float RecreateFeeRate = 0.1f;

    /// <summary>Сколько живёт предложение на голосовании.</summary>
    [DataField]
    public TimeSpan ProposalTimeout = TimeSpan.FromSeconds(60);

    /// <summary>
    ///     Минимальная длительность голосования. Даже если большинство набралось сразу (например, во фракции
    ///     один человек), предложение выполняется не раньше этого срока. Нужно для отладки голосования.
    /// </summary>
    [DataField]
    public TimeSpan MinVoteTime = TimeSpan.FromSeconds(5);

    /// <summary>
    ///     Пул ID кораблей фракции (ID песочных часов, ShuttleLink: athena1, athena2...). При покупке игрок выбирает
    ///     свободный ID из пула, и он записывается в ShuttleLink корабля. Размер пула ограничивает число кораблей.
    /// </summary>
    [DataField]
    public List<string> ShipIds = new();

    // ---- Рабочее состояние (заполняется сервером) ----

    [ViewVariables]
    public SotShipyardProposal? Proposal;

    [ViewVariables]
    public int LastUiHash;
}
