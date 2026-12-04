// Работа выполнена Claude (Anthropic).
// SPDX-FileCopyrightText: 2026 GromPlay739
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.Serialization;

namespace Content.Shared._Aquila.EventContent.Atlas739;

[Serializable, NetSerializable]
public enum SotShipyardUiKey : byte
{
    Key
}

/// <summary>Что делает участник на верфи.</summary>
[Serializable, NetSerializable]
public enum SotShipyardAction : byte
{
    Buy,
    Recreate,
    Sell
}

/// <summary>Состояние стыковочного шлюза верфи.</summary>
[Serializable, NetSerializable]
public enum SotShipyardDockStatus : byte
{
    /// <summary>На гриде консоли нет шлюза верфи своей стороны.</summary>
    Missing,
    Free,
    /// <summary>К шлюзу что-то пристыковано.</summary>
    Occupied
}

/// <summary>Купленный корабль фракции в списке окна.</summary>
[Serializable, NetSerializable]
public sealed class SotShipyardShipInfo
{
    /// <summary>ID корабля (он же ID песочных часов).</summary>
    public string ShipId = string.Empty;

    /// <summary>ID прототипа корабля из каталога.</summary>
    public string Vessel = string.Empty;

    public int Price;

    /// <summary>Пристыкован к шлюзу верфи (тогда доступно пересоздание).</summary>
    public bool Docked;
}

[Serializable, NetSerializable]
public sealed class SotShipyardBuiState : BoundUserInterfaceState
{
    public SotSide Side;
    public bool HasAccount;
    public int Balance;
    public SotShipyardDockStatus Dock;

    /// <summary>Купленные корабли фракции.</summary>
    public List<SotShipyardShipInfo> Ships = new();

    /// <summary>ID из пула фракции, не занятые другими кораблями.</summary>
    public List<string> FreeShipIds = new();

    /// <summary>Идёт пересоздание корабля, действия временно недоступны.</summary>
    public bool Busy;

    public float SellRate;
    public float RecreateFeeRate;

    // ---- Предложение на голосовании ----
    public SotShipyardAction? ProposalAction;
    public string? ProposalVessel;
    public string? ProposalShipId;
    public string ProposerName = string.Empty;
    public int Votes;
    public int Required;
    public List<NetEntity> Voters = new();
    public TimeSpan? ProposalExpires;

    /// <summary>Не раньше этого момента предложение может быть выполнено (минимальное время голосования).</summary>
    public TimeSpan? ProposalReadyAt;
}

/// <summary>
///     Просьба выполнить действие. Лидер фракции выполняет его сразу, остальные запускают голосование.
/// </summary>
[Serializable, NetSerializable]
public sealed class SotShipyardRequestMessage : BoundUserInterfaceMessage
{
    public SotShipyardAction Action;

    /// <summary>Для покупки: ID корабля из каталога.</summary>
    public string? Vessel;

    /// <summary>Для покупки: выбранный ID корабля из свободных. Для продажи и пересоздания: ID корабля.</summary>
    public string? ShipId;

    public SotShipyardRequestMessage(SotShipyardAction action, string? vessel = null, string? shipId = null)
    {
        Action = action;
        Vessel = vessel;
        ShipId = shipId;
    }
}

/// <summary>Поддержать предложение. Повторное нажатие снимает голос.</summary>
[Serializable, NetSerializable]
public sealed class SotShipyardVoteMessage : BoundUserInterfaceMessage
{
}

/// <summary>Отменить текущее предложение (может лидер или автор предложения).</summary>
[Serializable, NetSerializable]
public sealed class SotShipyardCancelMessage : BoundUserInterfaceMessage
{
}
