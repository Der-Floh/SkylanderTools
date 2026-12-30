using SDL;

using static SDL.SDL3;

namespace SkylanderTools.Common.Controller.Sdl3.Tests;

/// <summary>A gamepad that only exists inside SDL, which has to be started already.</summary>
internal sealed unsafe class VirtualGamepad : IDisposable
{
    private readonly SDL_JoystickID _id;
    private readonly SDL_Joystick* _handle;

    public VirtualGamepad(ushort vendorId = 0, ushort productId = 0)
    {
        SDL_VirtualJoystickDesc description;
        SDL_INIT_INTERFACE(out description);
        description.type = (ushort)SDL_JoystickType.SDL_JOYSTICK_TYPE_GAMEPAD;
        description.naxes = (ushort)SDL_GamepadAxis.SDL_GAMEPAD_AXIS_COUNT;
        description.nbuttons = (ushort)SDL_GamepadButton.SDL_GAMEPAD_BUTTON_COUNT;
        description.vendor_id = vendorId;
        description.product_id = productId;

        _id = SDL_AttachVirtualJoystick(&description);
        _handle = SDL_OpenJoystick(_id);
        if (_handle is null)
            throw new InvalidOperationException($"SDL has no virtual gamepad: {SDL_GetError()}");
    }

    public void Press(SDL_GamepadButton button) => SDL_SetJoystickVirtualButton(_handle, (int)button, true);

    public void Release(SDL_GamepadButton button) => SDL_SetJoystickVirtualButton(_handle, (int)button, false);

    public void Move(SDL_GamepadAxis axis, short position) => SDL_SetJoystickVirtualAxis(_handle, (int)axis, position);

    public void Dispose()
    {
        SDL_CloseJoystick(_handle);
        SDL_DetachVirtualJoystick(_id);
    }
}
