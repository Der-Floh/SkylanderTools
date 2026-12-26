import { dotnet } from './_framework/dotnet.js'

const { getConfig, getAssemblyExports, runMain } = await dotnet.create();
const { mainAssemblyName } = getConfig();
const app = (await getAssemblyExports(mainAssemblyName)).SkylanderTools.Editor.Browser.Program;

document.addEventListener('visibilitychange', () => {
    if (document.visibilityState === 'hidden')
        app.FlushSettingsAsync();
});

// Makes the browser ask whether to leave the page.
addEventListener('beforeunload', event => {
    if (app.HasUnsavedChanges())
        event.preventDefault();
});

await runMain(mainAssemblyName, [location.href]);
