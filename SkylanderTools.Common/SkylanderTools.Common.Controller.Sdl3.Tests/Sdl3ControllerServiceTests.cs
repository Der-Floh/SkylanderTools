using System.Collections.Concurrent;

using Microsoft.Extensions.Logging.Abstractions;

using SDL;

using Xunit;

namespace SkylanderTools.Common.Controller.Sdl3.Tests;

public sealed class Sdl3ControllerServiceTests : IDisposable
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan SeveralPolls = TimeSpan.FromMilliseconds(100);
    private static readonly TimeSpan LongerThanTheIgnoredTime = TimeSpan.FromMilliseconds(900);

    private readonly Sdl3ControllerService _service = new(NullLogger<Sdl3ControllerService>.Instance);
    private readonly BlockingCollection<ControllerAction> _actions = [];

    public Sdl3ControllerServiceTests() => _service.ActionPerformed += (_, action) => _actions.Add(action);

    public void Dispose() => _service.Dispose();

    [Fact]
    public void Sdl_IsAvailable() => Assert.Null(_service.UnavailableReason);

    [Theory]
    [InlineData(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_START, ControllerAction.TogglePortalMode)]
    [InlineData(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_EAST, ControllerAction.ExitPortalMode)]
    [InlineData(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_SOUTH, ControllerAction.Confirm)]
    [InlineData(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_WEST, ControllerAction.NextVariant)]
    [InlineData(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_NORTH, ControllerAction.SwapHalf)]
    [InlineData(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_LEFT_SHOULDER, ControllerAction.PreviousGame)]
    [InlineData(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_RIGHT_SHOULDER, ControllerAction.NextGame)]
    [InlineData(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_DPAD_DOWN, ControllerAction.MoveDown)]
    public void Button_PerformsItsAction(SDL_GamepadButton button, ControllerAction expected)
    {
        using var gamepad = new VirtualGamepad();
        Thread.Sleep(LongerThanTheIgnoredTime);

        gamepad.Press(button);

        Assert.Equal(expected, WaitForAction());
    }

    [Theory]
    [InlineData(SDL_GamepadAxis.SDL_GAMEPAD_AXIS_LEFTX, short.MinValue, ControllerAction.MoveLeft)]
    [InlineData(SDL_GamepadAxis.SDL_GAMEPAD_AXIS_LEFTX, short.MaxValue, ControllerAction.MoveRight)]
    [InlineData(SDL_GamepadAxis.SDL_GAMEPAD_AXIS_RIGHTY, short.MinValue, ControllerAction.MoveUp)]
    [InlineData(SDL_GamepadAxis.SDL_GAMEPAD_AXIS_RIGHTY, short.MaxValue, ControllerAction.MoveDown)]
    [InlineData(SDL_GamepadAxis.SDL_GAMEPAD_AXIS_RIGHT_TRIGGER, short.MaxValue, ControllerAction.NextGame)]
    public void Stick_PerformsItsAction(SDL_GamepadAxis axis, short position, ControllerAction expected)
    {
        using var gamepad = new VirtualGamepad();
        Thread.Sleep(LongerThanTheIgnoredTime);

        gamepad.Move(axis, position);

        Assert.Equal(expected, WaitForAction());
    }

    [Fact]
    public void HeldButton_CountsOnce()
    {
        using var gamepad = new VirtualGamepad();
        Thread.Sleep(LongerThanTheIgnoredTime);

        gamepad.Press(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_SOUTH);
        Assert.Equal(ControllerAction.Confirm, WaitForAction());
        Thread.Sleep(SeveralPolls);
        Assert.Empty(_actions);

        gamepad.Release(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_SOUTH);
        Thread.Sleep(SeveralPolls);
        gamepad.Press(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_SOUTH);
        Assert.Equal(ControllerAction.Confirm, WaitForAction());
    }

    [Fact]
    public void ButtonThatConnectsTheGamepad_IsIgnored()
    {
        using var gamepad = new VirtualGamepad();

        gamepad.Press(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_SOUTH);
        Thread.Sleep(LongerThanTheIgnoredTime);

        Assert.Empty(_actions);
    }

    private ControllerAction WaitForAction()
    {
        Assert.True(_actions.TryTake(out var action, Timeout), "No action was performed.");
        return action;
    }
}
