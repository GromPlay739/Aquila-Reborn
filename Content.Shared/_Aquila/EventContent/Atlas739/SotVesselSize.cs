// Работа выполнена Claude (Anthropic).
// SPDX-FileCopyrightText: 2026 GromPlay739
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.Serialization;

namespace Content.Shared._Aquila.EventContent.Atlas739;

/// <summary>Размер корабля в каталоге верфи. Категорий у кораблей нет, только размер.</summary>
[Serializable, NetSerializable]
public enum SotVesselSize : byte
{
    Small,
    Medium,
    Large
}
