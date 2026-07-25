using Microsoft.Extensions.Logging;

using SDL3;

namespace SkylanderTools.Common.Controller.Sdl3;

/// <summary>Polls connected gamepads through SDL3 and raises semantic navigation events. Events are
/// raised from the polling thread - consumers must marshal to their UI thread.</summary>
public sealed class Sdl3ControllerService : IControllerService
{
    private const short AxisDeadzone = 16384; // 50%
    private const int PollIntervalMilliseconds = 16;
    private const string VcRedistInfoUrl = "https://learn.microsoft.com/en-us/cpp/windows/latest-supported-vc-redist";

    private readonly ILogger<Sdl3ControllerService>? _logger;
    private readonly CancellationTokenSource _cts = new();
    private readonly Dictionary<uint, IntPtr> _gamepads = [];
    private readonly Dictionary<IntPtr, bool[]> _prevButtons = [];
    private readonly Dictionary<IntPtr, (short X, short Y)> _prevStick = [];
    private readonly Dictionary<IntPtr, (short X, short Y)> _prevRightStick = [];
    private readonly Dictionary<IntPtr, (short Left, short Right)> _prevTriggers = [];
    private readonly Task _pollTask;
    private readonly bool _initialized;

    /// <inheritdoc />
    public event EventHandler? PortalModeRequested;

    /// <inheritdoc />
    public event EventHandler? PortalModeExited;

    /// <inheritdoc />
    public event EventHandler<ControllerNavDirection>? NavigationMoved;

    /// <inheritdoc />
    public event EventHandler? SelectionConfirmed;

    /// <inheritdoc />
    public event EventHandler? NextVariantRequested;

    /// <inheritdoc />
    public event EventHandler? PreviousGameRequested;

    /// <inheritdoc />
    public event EventHandler? NextGameRequested;

    /// <inheritdoc />
    public bool IsAvailable => _initialized;

    /// <inheritdoc />
    public string? UnavailableReason { get; private set; }

    /// <inheritdoc />
    public string? UnavailableActionUrl { get; private set; }

    /// <summary>Initialises SDL's gamepad subsystem and starts polling. If SDL can't initialise the
    /// service stays inert rather than throwing, so a missing/blocked SDL runtime never breaks startup.</summary>
    public Sdl3ControllerService(ILogger<Sdl3ControllerService>? logger = null)
    {
        _logger = logger;

        bool initialized;
        try
        {
            initialized = SDL.Init(SDL.InitFlags.Gamepad);
        }
        catch (Exception ex) when (ex is DllNotFoundException or BadImageFormatException or TypeInitializationException)
        {
            // The native SDL3 library (or one of its own dependencies, e.g. the VC++ runtime) is
            // missing entirely - this throws before SDL_Init's managed body even runs, so it needs
            // its own catch distinct from the SDL_Init-returned-false path below.
            _logger?.LogError(ex, "Native SDL3 library could not be loaded, controller support disabled");
            UnavailableReason = "The SDL3 controller library could not be loaded. This is usually caused by a missing Visual C++ Redistributable.";
            UnavailableActionUrl = VcRedistInfoUrl;
            _pollTask = Task.CompletedTask;
            return;
        }

        if (!initialized)
        {
            var error = SDL.GetError();
            _logger?.LogError("SDL_Init failed, controller support disabled: {Error}", error);
            UnavailableReason = $"SDL failed to initialise: {error}";
            _pollTask = Task.CompletedTask;
            return;
        }

        _initialized = true;
        _pollTask = Task.Run(() => PollLoopAsync(_cts.Token));
    }

    private async Task PollLoopAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                ProcessEvents();
                PollGamepads();
            }
            catch (Exception ex)
            {
                // A throwing event subscriber must not kill polling and disable all controller input.
                _logger?.LogError(ex, "Unexpected error during controller poll; continuing.");
            }

            try
            {
                await Task.Delay(PollIntervalMilliseconds, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private void ProcessEvents()
    {
        while (SDL.PollEvent(out SDL.Event ev))
        {
            var type = (SDL.EventType)ev.Type;
            if (type == SDL.EventType.GamepadAdded)
                OpenGamepad(ev.GDevice.Which);
            else if (type == SDL.EventType.GamepadRemoved)
                CloseGamepad(ev.GDevice.Which);
        }
    }

    private void OpenGamepad(uint id)
    {
        var handle = SDL.OpenGamepad(id);
        if (handle == IntPtr.Zero)
            return;

        _gamepads[id] = handle;
        _prevButtons[handle] = new bool[(int)SDL.GamepadButton.Count];
        _prevStick[handle] = (0, 0);
        _prevRightStick[handle] = (0, 0);
        _prevTriggers[handle] = (
            SDL.GetGamepadAxis(handle, SDL.GamepadAxis.LeftTrigger),
            SDL.GetGamepadAxis(handle, SDL.GamepadAxis.RightTrigger));

        _logger?.LogInformation("Gamepad connected: {Id}", id);
    }

    private void CloseGamepad(uint id)
    {
        if (!_gamepads.TryGetValue(id, out var handle))
            return;

        _gamepads.Remove(id);
        _prevButtons.Remove(handle);
        _prevStick.Remove(handle);
        _prevRightStick.Remove(handle);
        _prevTriggers.Remove(handle);
        SDL.CloseGamepad(handle);

        _logger?.LogInformation("Gamepad disconnected: {Id}", id);
    }

    private void PollGamepads()
    {
        SDL.UpdateGamepads();

        foreach (var (_, handle) in _gamepads)
        {
            var buttons = _prevButtons[handle];

            CheckButton(handle, buttons, SDL.GamepadButton.Start, () => PortalModeRequested?.Invoke(this, EventArgs.Empty));
            CheckButton(handle, buttons, SDL.GamepadButton.Back, () => PortalModeRequested?.Invoke(this, EventArgs.Empty));
            CheckButton(handle, buttons, SDL.GamepadButton.LeftStick, () => PortalModeRequested?.Invoke(this, EventArgs.Empty));
            CheckButton(handle, buttons, SDL.GamepadButton.RightStick, () => PortalModeRequested?.Invoke(this, EventArgs.Empty));
            CheckButton(handle, buttons, SDL.GamepadButton.East, () => PortalModeExited?.Invoke(this, EventArgs.Empty));
            CheckButton(handle, buttons, SDL.GamepadButton.South, () => SelectionConfirmed?.Invoke(this, EventArgs.Empty));
            CheckButton(handle, buttons, SDL.GamepadButton.West, () => NextVariantRequested?.Invoke(this, EventArgs.Empty));
            CheckButton(handle, buttons, SDL.GamepadButton.North, () => NextVariantRequested?.Invoke(this, EventArgs.Empty));
            CheckButton(handle, buttons, SDL.GamepadButton.LeftShoulder, () => PreviousGameRequested?.Invoke(this, EventArgs.Empty));
            CheckButton(handle, buttons, SDL.GamepadButton.RightShoulder, () => NextGameRequested?.Invoke(this, EventArgs.Empty));
            CheckButton(handle, buttons, SDL.GamepadButton.DPadUp, () => NavigationMoved?.Invoke(this, ControllerNavDirection.Up));
            CheckButton(handle, buttons, SDL.GamepadButton.DPadDown, () => NavigationMoved?.Invoke(this, ControllerNavDirection.Down));
            CheckButton(handle, buttons, SDL.GamepadButton.DPadLeft, () => NavigationMoved?.Invoke(this, ControllerNavDirection.Left));
            CheckButton(handle, buttons, SDL.GamepadButton.DPadRight, () => NavigationMoved?.Invoke(this, ControllerNavDirection.Right));

            PollStickAxis(handle, SDL.GamepadAxis.LeftX, SDL.GamepadAxis.LeftY, _prevStick);
            PollStickAxis(handle, SDL.GamepadAxis.RightX, SDL.GamepadAxis.RightY, _prevRightStick);
            PollTriggers(handle);
        }
    }

    private static void CheckButton(IntPtr handle, bool[] previous, SDL.GamepadButton button, Action onPress)
    {
        var index = (int)button;
        var current = SDL.GetGamepadButton(handle, button);
        if (current && !previous[index])
            onPress();
        previous[index] = current;
    }

    private void PollStickAxis(IntPtr handle, SDL.GamepadAxis axisX, SDL.GamepadAxis axisY,
        Dictionary<IntPtr, (short X, short Y)> previous)
    {
        var x = SDL.GetGamepadAxis(handle, axisX);
        var y = SDL.GetGamepadAxis(handle, axisY);
        var (prevX, prevY) = previous[handle];

        if (x < -AxisDeadzone && prevX >= -AxisDeadzone)
            NavigationMoved?.Invoke(this, ControllerNavDirection.Left);
        else if (x > AxisDeadzone && prevX <= AxisDeadzone)
            NavigationMoved?.Invoke(this, ControllerNavDirection.Right);

        if (y < -AxisDeadzone && prevY >= -AxisDeadzone)
            NavigationMoved?.Invoke(this, ControllerNavDirection.Up);
        else if (y > AxisDeadzone && prevY <= AxisDeadzone)
            NavigationMoved?.Invoke(this, ControllerNavDirection.Down);

        previous[handle] = (x, y);
    }

    private void PollTriggers(IntPtr handle)
    {
        var left = SDL.GetGamepadAxis(handle, SDL.GamepadAxis.LeftTrigger);
        var right = SDL.GetGamepadAxis(handle, SDL.GamepadAxis.RightTrigger);
        var (prevLeft, prevRight) = _prevTriggers[handle];
        _prevTriggers[handle] = (left, right);

        if (left > AxisDeadzone && prevLeft <= AxisDeadzone)
            PreviousGameRequested?.Invoke(this, EventArgs.Empty);
        if (right > AxisDeadzone && prevRight <= AxisDeadzone)
            NextGameRequested?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _cts.Cancel();

        try
        {
            _pollTask.Wait(TimeSpan.FromSeconds(1));
        }
        catch (AggregateException)
        {
            // The poll loop was cancelled - nothing to report.
        }

        _cts.Dispose();

        foreach (var (_, handle) in _gamepads)
            SDL.CloseGamepad(handle);

        _gamepads.Clear();
        _prevButtons.Clear();
        _prevStick.Clear();
        _prevRightStick.Clear();
        _prevTriggers.Clear();

        if (_initialized)
            SDL.Quit();
    }
}
