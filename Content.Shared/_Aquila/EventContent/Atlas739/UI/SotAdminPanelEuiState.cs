// Работа выполнена Claude (Anthropic).

using Content.Shared._Aquila.EventContent.Atlas739.Types;
using Content.Shared.Eui;
using Robust.Shared.Serialization;

namespace Content.Shared._Aquila.EventContent.Atlas739.UI;

[Serializable, NetSerializable]
public sealed class SotAdminPanelEuiState : EuiStateBase
{
    /// <summary>Активно ли правило пресета SoT. Если нет, остальные поля пустые.</summary>
    public bool Active;
    public TimeSpan RoundDuration;
    public int BattleCount;
    public int? AthenaBalance;
    public int? ReapersBalance;
    public int AthenaPlayers;
    public int ReapersPlayers;
    public List<SotAdminBattleInfo> Battles = new();
    public List<SotAdminShipInfo> Ships = new();
}

[Serializable, NetSerializable]
public record struct SotAdminBattleInfo(
    int Number,
    string IdA,
    SotSide SideA,
    string IdB,
    SotSide SideB,
    bool Active,
    bool Interrupted,
    SotSide? WinnerSide,
    string? WinnerId,
    TimeSpan Duration);

[Serializable, NetSerializable]
public enum SotAdminShipStatus : byte
{
    Idle,
    Prepared,
    InBattle,
}

[Serializable, NetSerializable]
public record struct SotAdminShipInfo(
    NetEntity Grid,
    string Id,
    SotSide Side,
    string? VesselName,
    SotAdminShipStatus Status);

/// <summary>Просьба телепортировать админа к кораблю.</summary>
[Serializable, NetSerializable]
public sealed class SotAdminTeleportMessage : EuiMessageBase
{
    public NetEntity Grid;
}
