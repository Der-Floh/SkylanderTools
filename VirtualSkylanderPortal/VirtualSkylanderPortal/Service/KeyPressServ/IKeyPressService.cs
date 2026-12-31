using Avalonia.Input;

namespace VirtualSkylanderPortal.Service.KeyPressServ;

/// <summary>Presses keys for a controller. Everything reacts to them as to a keyboard, except that the arrow keys lead from one control to the next.</summary>
public interface IKeyPressService
{
    /// <summary>Presses a key and lets it go again, wherever the focus is.</summary>
    void Press(Key key);
}
