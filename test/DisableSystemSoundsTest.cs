using Chemo.Treatment.Sound;
using Microsoft.Win32;

namespace Chemo.Test
{
    public sealed class DisableSystemSoundsTest : IDisposable
    {
        private readonly string appEvents = @"Software\Chemo.Test\" + Guid.NewGuid();
        private string Root => @"HKEY_CURRENT_USER\" + appEvents;

        public void Dispose()
        {
            Registry.CurrentUser.DeleteSubKeyTree(appEvents, false);
        }

        [Fact]
        public void NoSoundsSchemeClearsEventsEvenWithoutExistingNoneSubkeys()
        {
            // Fresh Windows profiles only ship .Current and .Default under each event, not .None.
            Registry.SetValue(Root + @"\Schemes", "", ".Default", RegistryValueKind.String);
            Registry.SetValue(Root + @"\Schemes\Apps\.Default\SystemAsterisk\.Current", "", @"C:\Windows\media\Windows Background.wav", RegistryValueKind.String);
            Registry.SetValue(Root + @"\Schemes\Apps\.Default\SystemAsterisk\.Default", "", @"C:\Windows\media\Windows Background.wav", RegistryValueKind.String);
            Registry.SetValue(Root + @"\Schemes\Apps\MyApp\Beep\.Current", "", @"C:\app\beep.wav", RegistryValueKind.String);

            DisableSystemSounds.NoSoundsScheme setting = new(appEvents);

            Assert.False(setting.IsApplied());
            setting.Apply();
            Assert.True(setting.IsApplied());

            Assert.Equal(".None", Registry.GetValue(Root + @"\Schemes", "", null));
            Assert.Equal("", Registry.GetValue(Root + @"\Schemes\Apps\.Default\SystemAsterisk\.Current", "", null));
            Assert.Equal("", Registry.GetValue(Root + @"\Schemes\Apps\.Default\SystemAsterisk\.None", "", null));
            Assert.Equal("", Registry.GetValue(Root + @"\Schemes\Apps\MyApp\Beep\.Current", "", null));
            Assert.Equal("", Registry.GetValue(Root + @"\Schemes\Apps\MyApp\Beep\.None", "", null));
        }

        [Fact]
        public void NoSoundsSchemeDetectsModifiedNoneScheme()
        {
            // If the scheme is already .None but .Current still has a sound, mmsys.cpl shows "No Sounds (modified)".
            Registry.SetValue(Root + @"\Schemes", "", ".None", RegistryValueKind.String);
            Registry.SetValue(Root + @"\Schemes\Apps\.Default\SystemAsterisk\.Current", "", @"C:\Windows\media\Windows Background.wav", RegistryValueKind.String);

            DisableSystemSounds.NoSoundsScheme setting = new(appEvents);

            Assert.False(setting.IsApplied());
            setting.Apply();
            Assert.True(setting.IsApplied());
            Assert.Equal("", Registry.GetValue(Root + @"\Schemes\Apps\.Default\SystemAsterisk\.Current", "", null));
        }

        [Fact]
        public void NoSoundsSchemeLeavesControlPanelExcludedEventsAlone()
        {
            Registry.SetValue(Root + @"\Schemes", "", ".Default", RegistryValueKind.String);
            Registry.SetValue(Root + @"\EventLabels\Notification.Looping.Alarm", "ExcludeFromCPL", 1, RegistryValueKind.DWord);
            Registry.SetValue(Root + @"\EventLabels\WindowsLogon", "ExcludeFromCPL", 1, RegistryValueKind.DWord);
            Registry.SetValue(Root + @"\EventLabels\SystemAsterisk", "ExcludeFromCPL", 0, RegistryValueKind.DWord);

            Registry.SetValue(Root + @"\Schemes\Apps\.Default\Notification.Looping.Alarm\.Current", "", @"C:\Windows\media\Alarm01.wav", RegistryValueKind.String);
            Registry.SetValue(Root + @"\Schemes\Apps\.Default\WindowsLogon\.Current", "", @"C:\Windows\media\Windows Logon.wav", RegistryValueKind.String);
            Registry.SetValue(Root + @"\Schemes\Apps\.Default\SystemAsterisk\.Current", "", @"C:\Windows\media\Windows Background.wav", RegistryValueKind.String);

            DisableSystemSounds.NoSoundsScheme setting = new(appEvents);

            setting.Apply();

            Assert.True(setting.IsApplied());
            Assert.Equal(@"C:\Windows\media\Alarm01.wav", Registry.GetValue(Root + @"\Schemes\Apps\.Default\Notification.Looping.Alarm\.Current", "", null));
            Assert.Null(Registry.CurrentUser.OpenSubKey(appEvents + @"\Schemes\Apps\.Default\Notification.Looping.Alarm\.None"));
            Assert.Equal(@"C:\Windows\media\Windows Logon.wav", Registry.GetValue(Root + @"\Schemes\Apps\.Default\WindowsLogon\.Current", "", null));
            Assert.Null(Registry.CurrentUser.OpenSubKey(appEvents + @"\Schemes\Apps\.Default\WindowsLogon\.None"));
            Assert.Equal("", Registry.GetValue(Root + @"\Schemes\Apps\.Default\SystemAsterisk\.Current", "", null));
        }
    }
}
