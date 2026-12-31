using System.Diagnostics;

using Microsoft.Extensions.Logging;

using SDL;

using static SDL.SDL3;

namespace SkylanderTools.Common.Controller.Sdl3;

/// <summary>Reads connected gamepads through SDL3.</summary>
public sealed class Sdl3ControllerService : IControllerService
{
    private const short PressThreshold = 16384; // half of the way

    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(16);
    private static readonly TimeSpan StopTimeout = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan RepeatDelay = TimeSpan.FromMilliseconds(400);
    private static readonly TimeSpan RepeatInterval = TimeSpan.FromMilliseconds(100);

    // Wireless gamepads connect when a button is pressed, which isn't meant for the app.
    private static readonly TimeSpan IgnoredTimeAfterConnecting = TimeSpan.FromMilliseconds(500);

    private static readonly IReadOnlyDictionary<ControllerButton, Input> OpenInputs = new Dictionary<ControllerButton, Input>
    {
        [ControllerButton.Start] = new(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_START),
        [ControllerButton.Select] = new(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_BACK),
        [ControllerButton.LeftStick] = new(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_LEFT_STICK),
        [ControllerButton.RightStick] = new(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_RIGHT_STICK),
    };

    private static readonly IReadOnlyDictionary<Input, ControllerAction> Actions = new Dictionary<Input, ControllerAction>(
        OpenInputs.Values.Select(input => KeyValuePair.Create(input, ControllerAction.TogglePortalMode)))
    {
        [new(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_EAST)] = ControllerAction.ExitPortalMode,
        [new(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_SOUTH)] = ControllerAction.Confirm,
        [new(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_WEST)] = ControllerAction.NextVariant,
        [new(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_NORTH)] = ControllerAction.Edit,
        [new(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_LEFT_SHOULDER)] = ControllerAction.Previous,
        [new(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_RIGHT_SHOULDER)] = ControllerAction.Next,
        [new(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_DPAD_UP)] = ControllerAction.MoveUp,
        [new(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_DPAD_DOWN)] = ControllerAction.MoveDown,
        [new(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_DPAD_LEFT)] = ControllerAction.MoveLeft,
        [new(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_DPAD_RIGHT)] = ControllerAction.MoveRight,
        [new(SDL_GamepadAxis.SDL_GAMEPAD_AXIS_LEFTX, IsPositive: false)] = ControllerAction.MoveLeft,
        [new(SDL_GamepadAxis.SDL_GAMEPAD_AXIS_LEFTX, IsPositive: true)] = ControllerAction.MoveRight,
        [new(SDL_GamepadAxis.SDL_GAMEPAD_AXIS_LEFTY, IsPositive: false)] = ControllerAction.MoveUp,
        [new(SDL_GamepadAxis.SDL_GAMEPAD_AXIS_LEFTY, IsPositive: true)] = ControllerAction.MoveDown,
        [new(SDL_GamepadAxis.SDL_GAMEPAD_AXIS_RIGHTX, IsPositive: false)] = ControllerAction.MoveLeft,
        [new(SDL_GamepadAxis.SDL_GAMEPAD_AXIS_RIGHTX, IsPositive: true)] = ControllerAction.MoveRight,
        [new(SDL_GamepadAxis.SDL_GAMEPAD_AXIS_RIGHTY, IsPositive: false)] = ControllerAction.ScrollUp,
        [new(SDL_GamepadAxis.SDL_GAMEPAD_AXIS_RIGHTY, IsPositive: true)] = ControllerAction.ScrollDown,
        [new(SDL_GamepadAxis.SDL_GAMEPAD_AXIS_LEFT_TRIGGER, IsPositive: true)] = ControllerAction.SwapTop,
        [new(SDL_GamepadAxis.SDL_GAMEPAD_AXIS_RIGHT_TRIGGER, IsPositive: true)] = ControllerAction.SwapBottom,
    };

    private readonly ILogger<Sdl3ControllerService> _logger;
    private readonly CancellationTokenSource _polling = new();
    private readonly Dictionary<SDL_JoystickID, Gamepad> _gamepads = [];
    private readonly Task _pollTask = Task.CompletedTask;

    /// <inheritdoc/>
    public event EventHandler<ControllerInput>? InputReceived;

    /// <inheritdoc/>
    public ControllerButton OpenButton { get; set; }

    /// <inheritdoc/>
    public string? UnavailableReason { get; }

    /// <summary>Starts SDL and reads its gamepads. Without SDL the service stays silent, so that a missing
    /// library never keeps the app from starting.</summary>
    /// <param name="logger">Records connected gamepads and failures.</param>
    public Sdl3ControllerService(ILogger<Sdl3ControllerService> logger)
    {
        _logger = logger;

        try
        {
            SDL_SetHint(SDL_HINT_JOYSTICK_ALLOW_BACKGROUND_EVENTS, "1");
            if (!SDL_Init(SDL_InitFlags.SDL_INIT_GAMEPAD))
            {
                UnavailableReason = $"SDL failed to start: {SDL_GetError()}";
                _logger.LogError("{Reason}", UnavailableReason);
                return;
            }
        }
        catch (Exception ex) when (ex is DllNotFoundException or BadImageFormatException or TypeInitializationException)
        {
            UnavailableReason = "The SDL3 controller library could not be loaded.";
            _logger.LogError(ex, "The native SDL3 library could not be loaded");
            return;
        }

        _pollTask = Task.Run(() => PollLoopAsync(_polling.Token));
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _polling.Cancel();
        _pollTask.Wait(StopTimeout);
        _polling.Dispose();

        if (UnavailableReason is not null)
            return;

        foreach (var gamepad in _gamepads.Values)
            gamepad.Dispose();
        _gamepads.Clear();
        SDL_Quit();
    }

    private async Task PollLoopAsync(CancellationToken cancellationToken)
    {
        using var timer = new PeriodicTimer(PollInterval);
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                UpdateConnections();
                foreach (var gamepad in _gamepads.Values)
                    Poll(gamepad);
                await timer.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception ex)
            {
                // A failing event handler must not end the controller support.
                _logger.LogError(ex, "Unexpected error while reading the gamepads");
            }
        }
    }

    private unsafe void UpdateConnections()
    {
        SDL_Event e;
        while (SDL_PollEvent(&e))
        {
            switch (e.Type)
            {
                case SDL_EventType.SDL_EVENT_GAMEPAD_ADDED:
                    Connect(e.gdevice.which);
                    break;
                case SDL_EventType.SDL_EVENT_GAMEPAD_REMOVED:
                    Disconnect(e.gdevice.which);
                    break;
            }
        }
    }

    private unsafe void Connect(SDL_JoystickID id)
    {
        var handle = SDL_OpenGamepad(id);
        if (handle is null)
            return;

        var gamepad = new Gamepad(handle);
        _gamepads[id] = gamepad;
        _logger.LogInformation("Gamepad connected: {Id}, layout={Layout}", id, gamepad.Layout);
    }

    private void Disconnect(SDL_JoystickID id)
    {
        if (!_gamepads.Remove(id, out var gamepad))
            return;

        gamepad.Dispose();
        _logger.LogInformation("Gamepad disconnected: {Id}", id);
    }

    private void Poll(Gamepad gamepad)
    {
        foreach (var (input, action) in Actions)
        {
            if (IsPerformed(gamepad, input, action) && (action != ControllerAction.TogglePortalMode || input == OpenInputs[OpenButton]))
                InputReceived?.Invoke(this, new ControllerInput(action, gamepad.Layout));
        }
    }

    private static bool IsPerformed(Gamepad gamepad, Input input, ControllerAction action)
    {
        var now = gamepad.TimeSinceConnecting;
        var actsOnRelease = action is ControllerAction.TogglePortalMode or ControllerAction.ExitPortalMode;
        if (!gamepad.IsPressed(input))
            return gamepad.Presses.Remove(input, out var last) && !last.IsIgnored && actsOnRelease;

        if (!gamepad.Presses.TryGetValue(input, out var press))
        {
            press = new Press(now < IgnoredTimeAfterConnecting, NextRepeat: now + RepeatDelay);
            gamepad.Presses[input] = press;
            return !press.IsIgnored && !actsOnRelease;
        }

        if (press.IsIgnored || now < press.NextRepeat
            || action is not (ControllerAction.MoveUp or ControllerAction.MoveDown or ControllerAction.MoveLeft or ControllerAction.MoveRight
                or ControllerAction.ScrollUp or ControllerAction.ScrollDown))
            return false;

        gamepad.Presses[input] = press with { NextRepeat = now + RepeatInterval };
        return true;
    }

    /// <summary>A button, or a direction of a stick or trigger.</summary>
    private readonly record struct Input(SDL_GamepadButton Button, SDL_GamepadAxis Axis, bool IsPositive)
    {
        public Input(SDL_GamepadButton button) : this(button, SDL_GamepadAxis.SDL_GAMEPAD_AXIS_INVALID, IsPositive: false) { }

        public Input(SDL_GamepadAxis axis, bool IsPositive) : this(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_INVALID, axis, IsPositive) { }
    }

    private readonly record struct Press(bool IsIgnored, TimeSpan NextRepeat);

    private sealed unsafe class Gamepad(SDL_Gamepad* handle) : IDisposable
    {
        private readonly Stopwatch _connected = Stopwatch.StartNew();

        public TimeSpan TimeSinceConnecting => _connected.Elapsed;

        /// <summary>What is held down right now.</summary>
        public Dictionary<Input, Press> Presses { get; } = [];

        public ControllerLayout Layout { get; } = SDL_GetGamepadButtonLabel(handle, SDL_GamepadButton.SDL_GAMEPAD_BUTTON_SOUTH) switch
        {
            SDL_GamepadButtonLabel.SDL_GAMEPAD_BUTTON_LABEL_CROSS => ControllerLayout.PlayStation,
            SDL_GamepadButtonLabel.SDL_GAMEPAD_BUTTON_LABEL_B => ControllerLayout.Nintendo,
            _ => ControllerLayout.Xbox,
        };

        public bool IsPressed(Input input)
        {
            if (input.Axis == SDL_GamepadAxis.SDL_GAMEPAD_AXIS_INVALID)
                return SDL_GetGamepadButton(handle, input.Button);

            var position = SDL_GetGamepadAxis(handle, input.Axis);
            return input.IsPositive ? position > PressThreshold : position < -PressThreshold;
        }

        public void Dispose() => SDL_CloseGamepad(handle);
    }
}
