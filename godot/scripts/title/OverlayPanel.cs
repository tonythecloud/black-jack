using System;
using Godot;

namespace BlackjackGodot;

/// <summary>
/// Reusable pop-up panel for the title screen (Settings, How to Play, Host, Join).
/// Escape / controller B / the Close button all close it.
/// In the Inspector, set FirstFocus (what gets keyboard focus when it opens) and CloseButton.
/// </summary>
public partial class OverlayPanel : PanelContainer
{
	[Export] public Control? FirstFocus { get; set; }
	[Export] public Button? CloseButton { get; set; }

	public event Action? Closed;

	public override void _Ready()
	{
		Visible = false;
		if (CloseButton is not null)
			CloseButton.Pressed += OnBackRequested;
	}

	public virtual void Open()
	{
		Visible = true;
		(FirstFocus ?? CloseButton)?.GrabFocus();
	}

	public void Close()
	{
		Visible = false;
		Closed?.Invoke();
	}

	/// <summary>Called by Escape / B / Close. Host and Join override this to cancel a connection first.</summary>
	protected virtual void OnBackRequested() => Close();

	public override void _UnhandledInput(InputEvent @event)
	{
		if (Visible && @event.IsActionPressed("ui_cancel"))
		{
			GetViewport().SetInputAsHandled();
			OnBackRequested();
		}
	}
}
