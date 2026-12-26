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

    // Wireless gamepads connect when a button is pressed, which isn't meant for the app.
    private static readonly TimeSpan IgnoredTimeAfterConnecting = TimeSpan.FromMilliseconds(500);

    private static readonly IReadOnlyDictionary<SDL_GamepadButton, ControllerAction> ButtonActions = new Dictionary<SDL_GamepadButton, ControllerAction>
    {
        [SDL_GamepadButton.SDL_GAMEPAD_BUTTON_START] = ControllerAction.TogglePortalMode,
        [SDL_GamepadButton.SDL_GAMEPAD_BUTTON_BACK] = ControllerAction.TogglePortalMode,
        [SDL_GamepadButton.SDL_GAMEPAD_BUTTON_LEFT_STICK] = ControllerAction.TogglePortalMode,
        [SDL_GamepadButton.SDL_GAMEPAD_BUTTON_RIGHT_STICK] = ControllerAction.TogglePortalMode,
        [SDL_GamepadButton.SDL_GAMEPAD_BUTTON_EAST] = ControllerAction.ExitPortalMode,
        [SDL_GamepadButton.SDL_GAMEPAD_BUTTON_SOUTH] = ControllerAction.Confirm,
        [SDL_GamepadButton.SDL_GAMEPAD_BUTTON_WEST] = ControllerAction.NextVariant,
        [SDL_GamepadButton.SDL_GAMEPAD_BUTTON_NORTH] = ControllerAction.NextVariant,
        [SDL_GamepadButton.SDL_GAMEPAD_BUTTON_LEFT_SHOULDER] = ControllerAction.PreviousGame,
        [SDL_GamepadButton.SDL_GAMEPAD_BUTTON_RIGHT_SHOULDER] = ControllerAction.NextGame,
        [SDL_GamepadButton.SDL_GAMEPAD_BUTTON_DPAD_UP] = ControllerAction.MoveUp,
        [SDL_GamepadButton.SDL_GAMEPAD_BUTTON_DPAD_DOWN] = ControllerAction.MoveDown,
        [SDL_GamepadButton.SDL_GAMEPAD_BUTTON_DPAD_LEFT] = ControllerAction.MoveLeft,
        [SDL_GamepadButton.SDL_GAMEPAD_BUTTON_DPAD_RIGHT] = ControllerAction.MoveRight,
    };

    private static readonly IReadOnlyDictionary<(SDL_GamepadAxis Axis, bool IsPositive), ControllerAction> AxisActions = new Dictionary<(SDL_GamepadAxis, bool), ControllerAction>
    {
        [(SDL_GamepadAxis.SDL_GAMEPAD_AXIS_LEFTX, false)] = ControllerAction.MoveLeft,
        [(SDL_GamepadAxis.SDL_GAMEPAD_AXIS_LEFTX, true)] = ControllerAction.MoveRight,
        [(SDL_GamepadAxis.SDL_GAMEPAD_AXIS_LEFTY, false)] = ControllerAction.MoveUp,
        [(SDL_GamepadAxis.SDL_GAMEPAD_AXIS_LEFTY, true)] = ControllerAction.MoveDown,
        [(SDL_GamepadAxis.SDL_GAMEPAD_AXIS_RIGHTX, false)] = ControllerAction.MoveLeft,
        [(SDL_GamepadAxis.SDL_GAMEPAD_AXIS_RIGHTX, true)] = ControllerAction.MoveRight,
        [(SDL_GamepadAxis.SDL_GAMEPAD_AXIS_RIGHTY, false)] = ControllerAction.MoveUp,
        [(SDL_GamepadAxis.SDL_GAMEPAD_AXIS_RIGHTY, true)] = ControllerAction.MoveDown,
        [(SDL_GamepadAxis.SDL_GAMEPAD_AXIS_LEFT_TRIGGER, true)] = ControllerAction.PreviousGame,
        [(SDL_GamepadAxis.SDL_GAMEPAD_AXIS_RIGHT_TRIGGER, true)] = ControllerAction.NextGame,
    };

    private readonly ILogger<Sdl3ControllerService> _logger;
    private readonly CancellationTokenSource _polling = new();
    private readonly Dictionary<SDL_JoystickID, Gamepad> _gamepads = [];
    private readonly Task _pollTask = Task.CompletedTask;

    /// <inheritdoc/>
    public event EventHandler<ControllerAction>? ActionPerformed;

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

        _gamepads[id] = new Gamepad(handle);
        _logger.LogInformation("Gamepad connected: {Id}", id);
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
        var actions = ReadPressed(gamepad);
        if (gamepad.TimeSinceConnecting.Elapsed < IgnoredTimeAfterConnecting)
            return;

        foreach (var action in actions)
            ActionPerformed?.Invoke(this, action);
    }

    // Returns the actions of what wasn't pressed before, so that holding a button counts only once.
    private static IReadOnlyList<ControllerAction> ReadPressed(Gamepad gamepad)
    {
        var actions = new List<ControllerAction>();
        foreach (var (button, action) in ButtonActions)
        {
            if (Changes(gamepad.PressedButtons, button, gamepad.IsPressed(button)))
                actions.Add(action);
        }
        foreach (var (direction, action) in AxisActions)
        {
            var value = gamepad.GetPosition(direction.Axis);
            if (Changes(gamepad.PressedDirections, direction, direction.IsPositive ? value > PressThreshold : value < -PressThreshold))
                actions.Add(action);
        }
        return actions;
    }

    private static bool Changes<T>(HashSet<T> pressed, T input, bool isPressed)
    {
        if (isPressed)
            return pressed.Add(input);

        pressed.Remove(input);
        return false;
    }

    private sealed unsafe class Gamepad(SDL_Gamepad* handle) : IDisposable
    {
        public Stopwatch TimeSinceConnecting { get; } = Stopwatch.StartNew();

        public HashSet<SDL_GamepadButton> PressedButtons { get; } = [];

        public HashSet<(SDL_GamepadAxis Axis, bool IsPositive)> PressedDirections { get; } = [];

        public bool IsPressed(SDL_GamepadButton button) => SDL_GetGamepadButton(handle, button);

        public short GetPosition(SDL_GamepadAxis axis) => SDL_GetGamepadAxis(handle, axis);

        public void Dispose() => SDL_CloseGamepad(handle);
    }
}
