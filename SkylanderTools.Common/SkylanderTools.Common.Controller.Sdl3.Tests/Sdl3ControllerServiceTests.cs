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
    private readonly BlockingCollection<ControllerInput> _inputs = [];

    public Sdl3ControllerServiceTests() => _service.InputReceived += (_, input) => _inputs.Add(input);

    public void Dispose() => _service.Dispose();

    [Fact]
    public void Sdl_IsAvailable() => Assert.Null(_service.UnavailableReason);

    [Theory]
    [InlineData(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_SOUTH, ControllerAction.Confirm)]
    [InlineData(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_WEST, ControllerAction.NextVariant)]
    [InlineData(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_NORTH, ControllerAction.Edit)]
    [InlineData(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_LEFT_SHOULDER, ControllerAction.Previous)]
    [InlineData(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_RIGHT_SHOULDER, ControllerAction.Next)]
    [InlineData(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_DPAD_DOWN, ControllerAction.MoveDown)]
    public void Button_PerformsItsAction(SDL_GamepadButton button, ControllerAction expected)
    {
        using var gamepad = Connect();

        gamepad.Press(button);

        Assert.Equal(expected, WaitForInput().Action);
    }

    [Theory]
    [InlineData(ControllerButton.Start, SDL_GamepadButton.SDL_GAMEPAD_BUTTON_START, ControllerAction.TogglePortalMode)]
    [InlineData(ControllerButton.RightStick, SDL_GamepadButton.SDL_GAMEPAD_BUTTON_RIGHT_STICK, ControllerAction.TogglePortalMode)]
    [InlineData(ControllerButton.Start, SDL_GamepadButton.SDL_GAMEPAD_BUTTON_EAST, ControllerAction.ExitPortalMode)]
    public void ButtonThatChangesTheFocus_ActsWhenItIsLetGo(ControllerButton openButton, SDL_GamepadButton button, ControllerAction expected)
    {
        _service.OpenButton = openButton;
        using var gamepad = Connect();

        gamepad.Press(button);
        Thread.Sleep(SeveralPolls);
        Assert.Empty(_inputs);

        gamepad.Release(button);
        Assert.Equal(expected, WaitForInput().Action);
    }

    [Fact]
    public void OnlyTheChosenButton_OpensTheApp()
    {
        _service.OpenButton = ControllerButton.Select;
        using var gamepad = Connect();

        foreach (var button in new[] { SDL_GamepadButton.SDL_GAMEPAD_BUTTON_START, SDL_GamepadButton.SDL_GAMEPAD_BUTTON_LEFT_STICK, SDL_GamepadButton.SDL_GAMEPAD_BUTTON_RIGHT_STICK })
        {
            gamepad.Press(button);
            Thread.Sleep(SeveralPolls);
            gamepad.Release(button);
            Thread.Sleep(SeveralPolls);
        }

        Assert.Empty(_inputs);
    }

    [Theory]
    [InlineData(SDL_GamepadAxis.SDL_GAMEPAD_AXIS_LEFTX, short.MinValue, ControllerAction.MoveLeft)]
    [InlineData(SDL_GamepadAxis.SDL_GAMEPAD_AXIS_LEFTX, short.MaxValue, ControllerAction.MoveRight)]
    [InlineData(SDL_GamepadAxis.SDL_GAMEPAD_AXIS_RIGHTY, short.MinValue, ControllerAction.ScrollUp)]
    [InlineData(SDL_GamepadAxis.SDL_GAMEPAD_AXIS_RIGHTY, short.MaxValue, ControllerAction.ScrollDown)]
    [InlineData(SDL_GamepadAxis.SDL_GAMEPAD_AXIS_LEFT_TRIGGER, short.MaxValue, ControllerAction.SwapTop)]
    [InlineData(SDL_GamepadAxis.SDL_GAMEPAD_AXIS_RIGHT_TRIGGER, short.MaxValue, ControllerAction.SwapBottom)]
    public void Stick_PerformsItsAction(SDL_GamepadAxis axis, short position, ControllerAction expected)
    {
        using var gamepad = Connect();

        gamepad.Move(axis, position);

        Assert.Equal(expected, WaitForInput().Action);
    }

    [Fact]
    public void HeldButton_CountsOnce()
    {
        using var gamepad = Connect();

        gamepad.Press(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_SOUTH);
        Assert.Equal(ControllerAction.Confirm, WaitForInput().Action);
        Thread.Sleep(LongerThanTheIgnoredTime);
        Assert.Empty(_inputs);

        gamepad.Release(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_SOUTH);
        Thread.Sleep(SeveralPolls);
        gamepad.Press(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_SOUTH);
        Assert.Equal(ControllerAction.Confirm, WaitForInput().Action);
    }

    [Fact]
    public void HeldDirection_IsRepeatedUntilItIsLetGo()
    {
        using var gamepad = Connect();

        gamepad.Move(SDL_GamepadAxis.SDL_GAMEPAD_AXIS_LEFTY, short.MaxValue);
        Assert.Equal(ControllerAction.MoveDown, WaitForInput().Action);
        Thread.Sleep(SeveralPolls);
        Assert.Empty(_inputs);
        Assert.Equal(ControllerAction.MoveDown, WaitForInput().Action);
        Assert.Equal(ControllerAction.MoveDown, WaitForInput().Action);

        gamepad.Move(SDL_GamepadAxis.SDL_GAMEPAD_AXIS_LEFTY, 0);
        Thread.Sleep(SeveralPolls);
        while (_inputs.TryTake(out _)) { }
        Thread.Sleep(LongerThanTheIgnoredTime);
        Assert.Empty(_inputs);
    }

    [Theory]
    [InlineData(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_SOUTH)]
    [InlineData(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_START)]
    public void ButtonThatConnectsTheGamepad_IsIgnored(SDL_GamepadButton button)
    {
        using var gamepad = new VirtualGamepad();

        gamepad.Press(button);
        Thread.Sleep(LongerThanTheIgnoredTime);
        gamepad.Release(button);
        Thread.Sleep(SeveralPolls);

        Assert.Empty(_inputs);
    }

    [Theory]
    [InlineData(0x045E, 0x0B12, ControllerLayout.Xbox)] // Xbox Series
    [InlineData(0x054C, 0x0268, ControllerLayout.PlayStation)] // DualShock 3
    [InlineData(0x054C, 0x0CE6, ControllerLayout.PlayStation)] // DualSense
    [InlineData(0x057E, 0x2009, ControllerLayout.Nintendo)] // Switch Pro
    [InlineData(0, 0, ControllerLayout.Xbox)]
    public void Layout_IsThatOfTheController(ushort vendorId, ushort productId, ControllerLayout expected)
    {
        using var gamepad = Connect(vendorId, productId);

        gamepad.Press(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_SOUTH);

        Assert.Equal(expected, WaitForInput().Layout);
    }

    private static VirtualGamepad Connect(ushort vendorId = 0, ushort productId = 0)
    {
        var gamepad = new VirtualGamepad(vendorId, productId);
        Thread.Sleep(LongerThanTheIgnoredTime);
        return gamepad;
    }

    private ControllerInput WaitForInput()
    {
        Assert.True(_inputs.TryTake(out var input, Timeout), "There was no input.");
        return input;
    }
}
