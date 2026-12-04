// Работа выполнена Claude (Anthropic).
// SPDX-FileCopyrightText: 2026 GromPlay739
//
// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Shared._Aquila.EventContent.Atlas739;

/// <summary>
///     Предложение участника верфи, ожидающее голосования экипажа (как голосование у песочных часов).
///     Лидер фракции выполняет действия сразу, остальные создают такое предложение.
///     Живёт только на сервере, на клиент не передаётся.
/// </summary>
public sealed class SotShipyardProposal
{
    public SotShipyardAction Action;

    /// <summary>Для покупки: ID корабля из каталога. Для продажи и пересоздания не используется.</summary>
    public string? Vessel;

    /// <summary>Для покупки: выбранный ID корабля. Для продажи и пересоздания: ID корабля, с которым действуем.</summary>
    public string? ShipId;

    public EntityUid Proposer;

    /// <summary>Когда предложение создано (в CurTime сервера). До Created + MinVoteTime оно не выполняется.</summary>
    public TimeSpan Created;

    /// <summary>Когда предложение сгорит (в CurTime сервера).</summary>
    public TimeSpan Expires;

    public HashSet<EntityUid> Voters = new();
}
