namespace SkylanderTools.Common.Avalonia.Service.LifetimeServ;

public interface IAppLifetimeService
{
    /// <summary>Closes the app the way its window does: everything is stored on the way out, and unsaved changes can stop it.</summary>
    void Close();
}
