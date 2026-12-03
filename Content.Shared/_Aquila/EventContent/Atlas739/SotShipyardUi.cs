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

/// <summary>Где купленный корабль фракции.</summary>
[Serializable, NetSerializable]
public enum SotShipyardShipStatus : byte
{
    None,
    /// <summary>Пристыкован к шлюзу верфи: можно пересоздать или продать.</summary>
    Docked,
    /// <summary>Существует, но не в доке (в рейсе или бою).</summary>
    Away
}

[Serializable, NetSerializable]
public sealed class SotShipyardBuiState : BoundUserInterfaceState
{
    public SotSide Side;
    public bool HasAccount;
    public int Balance;
    public SotShipyardDockStatus Dock;
    public SotShipyardShipStatus Ship;

    /// <summary>ID прототипа купленного корабля (если он есть).</summary>
    public string? OwnedVessel;

    /// <summary>Идёт пересоздание корабля, действия временно недоступны.</summary>
    public bool Busy;

    public float SellRate;
    public float RecreateFeeRate;

    // ---- Предложение на голосовании ----
    public SotShipyardAction? ProposalAction;
    public string? ProposalVessel;
    public string ProposerName = string.Empty;
    public int Votes;
    public int Required;
    public List<NetEntity> Voters = new();
    public TimeSpan? ProposalExpires;
}

/// <summary>
///     Просьба выполнить действие. Лидер фракции выполняет его сразу, остальные запускают голосование.
/// </summary>
[Serializable, NetSerializable]
public sealed class SotShipyardRequestMessage : BoundUserInterfaceMessage
{
    public SotShipyardAction Action;

    /// <summary>Для покупки: ID корабля.</summary>
    public string? Vessel;

    public SotShipyardRequestMessage(SotShipyardAction action, string? vessel = null)
    {
        Action = action;
        Vessel = vessel;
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
