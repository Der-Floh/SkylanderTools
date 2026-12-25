using System.Diagnostics;

using Microsoft.Extensions.Logging;

using SDL3;

namespace SkylanderTools.Common.Controller.Sdl3;

/// <summary>Reads connected gamepads through SDL3.</summary>
public sealed class Sdl3ControllerService : IControllerService
{
    private const short PressThreshold = 16384; // half of the way
    private const string VcRedistInfoUrl = "https://learn.microsoft.com/en-us/cpp/windows/latest-supported-vc-redist";

    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(16);
    private static readonly TimeSpan StopTimeout = TimeSpan.FromSeconds(1);

    // Wireless gamepads connect when a button is pressed, which isn't meant for the app.
    private static readonly TimeSpan IgnoredTimeAfterConnecting = TimeSpan.FromMilliseconds(500);

    private static readonly IReadOnlyDictionary<SDL.GamepadButton, ControllerAction> ButtonActions = new Dictionary<SDL.GamepadButton, ControllerAction>
    {
        [SDL.GamepadButton.Start] = ControllerAction.TogglePortalMode,
        [SDL.GamepadButton.Back] = ControllerAction.TogglePortalMode,
        [SDL.GamepadButton.LeftStick] = ControllerAction.TogglePortalMode,
        [SDL.GamepadButton.RightStick] = ControllerAction.TogglePortalMode,
        [SDL.GamepadButton.East] = ControllerAction.ExitPortalMode,
        [SDL.GamepadButton.South] = ControllerAction.Confirm,
        [SDL.GamepadButton.West] = ControllerAction.NextVariant,
        [SDL.GamepadButton.North] = ControllerAction.NextVariant,
        [SDL.GamepadButton.LeftShoulder] = ControllerAction.PreviousGame,
        [SDL.GamepadButton.RightShoulder] = ControllerAction.NextGame,
        [SDL.GamepadButton.DPadUp] = ControllerAction.MoveUp,
        [SDL.GamepadButton.DPadDown] = ControllerAction.MoveDown,
        [SDL.GamepadButton.DPadLeft] = ControllerAction.MoveLeft,
        [SDL.GamepadButton.DPadRight] = ControllerAction.MoveRight,
    };

    private static readonly IReadOnlyDictionary<(SDL.GamepadAxis Axis, bool IsPositive), ControllerAction> AxisActions = new Dictionary<(SDL.GamepadAxis, bool), ControllerAction>
    {
        [(SDL.GamepadAxis.LeftX, false)] = ControllerAction.MoveLeft,
        [(SDL.GamepadAxis.LeftX, true)] = ControllerAction.MoveRight,
        [(SDL.GamepadAxis.LeftY, false)] = ControllerAction.MoveUp,
        [(SDL.GamepadAxis.LeftY, true)] = ControllerAction.MoveDown,
        [(SDL.GamepadAxis.RightX, false)] = ControllerAction.MoveLeft,
        [(SDL.GamepadAxis.RightX, true)] = ControllerAction.MoveRight,
        [(SDL.GamepadAxis.RightY, false)] = ControllerAction.MoveUp,
        [(SDL.GamepadAxis.RightY, true)] = ControllerAction.MoveDown,
        [(SDL.GamepadAxis.LeftTrigger, true)] = ControllerAction.PreviousGame,
        [(SDL.GamepadAxis.RightTrigger, true)] = ControllerAction.NextGame,
    };

    private readonly ILogger<Sdl3ControllerService> _logger;
    private readonly CancellationTokenSource _polling = new();
    private readonly Dictionary<uint, Gamepad> _gamepads = [];
    private readonly Task _pollTask = Task.CompletedTask;

    /// <inheritdoc/>
    public event EventHandler<ControllerAction>? ActionPerformed;

    /// <inheritdoc/>
    public string? UnavailableReason { get; }

    /// <inheritdoc/>
    public string? UnavailableActionUrl { get; }

    /// <summary>Starts SDL and reads its gamepads. Without SDL the service stays silent, so that a missing
    /// library never keeps the app from starting.</summary>
    /// <param name="logger">Records connected gamepads and failures.</param>
    public Sdl3ControllerService(ILogger<Sdl3ControllerService> logger)
    {
        _logger = logger;

        try
        {
            if (!SDL.Init(SDL.InitFlags.Gamepad))
            {
                UnavailableReason = $"SDL failed to start: {SDL.GetError()}";
                _logger.LogError("{Reason}", UnavailableReason);
                return;
            }
        }
        catch (Exception ex) when (ex is DllNotFoundException or BadImageFormatException or TypeInitializationException)
        {
            _logger.LogError(ex, "The native SDL3 library could not be loaded");
            UnavailableReason = "The SDL3 controller library could not be loaded.";
            if (OperatingSystem.IsWindows())
            {
                UnavailableReason += " This is usually caused by a missing Visual C++ Redistributable. Click here to get it.";
                UnavailableActionUrl = VcRedistInfoUrl;
            }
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
            SDL.CloseGamepad(gamepad.Handle);
        _gamepads.Clear();
        SDL.Quit();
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

    private void UpdateConnections()
    {
        while (SDL.PollEvent(out var e))
        {
            switch ((SDL.EventType)e.Type)
            {
                case SDL.EventType.GamepadAdded:
                    Connect(e.GDevice.Which);
                    break;
                case SDL.EventType.GamepadRemoved:
                    Disconnect(e.GDevice.Which);
                    break;
            }
        }
    }

    private void Connect(uint id)
    {
        var handle = SDL.OpenGamepad(id);
        if (handle == IntPtr.Zero)
            return;

        _gamepads[id] = new Gamepad(handle);
        _logger.LogInformation("Gamepad connected: {Id}", id);
    }

    private void Disconnect(uint id)
    {
        if (!_gamepads.Remove(id, out var gamepad))
            return;

        SDL.CloseGamepad(gamepad.Handle);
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
            if (Changes(gamepad.PressedButtons, button, SDL.GetGamepadButton(gamepad.Handle, button)))
                actions.Add(action);
        }
        foreach (var (direction, action) in AxisActions)
        {
            var value = SDL.GetGamepadAxis(gamepad.Handle, direction.Axis);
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

    private sealed record Gamepad(IntPtr Handle)
    {
        public Stopwatch TimeSinceConnecting { get; } = Stopwatch.StartNew();

        public HashSet<SDL.GamepadButton> PressedButtons { get; } = [];

        public HashSet<(SDL.GamepadAxis Axis, bool IsPositive)> PressedDirections { get; } = [];
    }
}
