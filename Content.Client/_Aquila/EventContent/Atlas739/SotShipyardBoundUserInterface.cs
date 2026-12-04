// Работа выполнена Claude (Anthropic).
// SPDX-FileCopyrightText: 2026 GromPlay739
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared._Aquila.EventContent.Atlas739;
using JetBrains.Annotations;
using Robust.Client.UserInterface;

namespace Content.Client._Aquila.EventContent.Atlas739;

[UsedImplicitly]
public sealed class SotShipyardBoundUserInterface : BoundUserInterface
{
    [ViewVariables]
    private SotShipyardWindow? _window;

    public SotShipyardBoundUserInterface(EntityUid owner, Enum uiKey) : base(owner, uiKey)
    {
    }

    protected override void Open()
    {
        base.Open();

        _window = this.CreateWindowCenteredLeft<SotShipyardWindow>();
        _window.OnRequest += (action, vessel, shipId) => SendMessage(new SotShipyardRequestMessage(action, vessel, shipId));
        _window.OnVote += () => SendMessage(new SotShipyardVoteMessage());
        _window.OnCancel += () => SendMessage(new SotShipyardCancelMessage());
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);

        if (state is not SotShipyardBuiState bState)
            return;

        _window?.UpdateState(bState);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (!disposing)
            return;

        _window?.Close();
        _window = null;
    }
}
