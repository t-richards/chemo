using Chemo.Settings;
using Microsoft.Win32;

namespace Chemo.Treatment.Sound
{
    internal sealed class DisableSystemSounds : SettingsTreatment
    {
        private const string NotificationSettings = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings";

        public override string Name => "Turn off system sounds";

        public override string Description =>
            "Switches to the No Sounds scheme and turns off notification sounds and the startup sound, so Windows " +
            "stops making noise for notifications, errors, and other events. Alarms, calls, music, and videos still play sound.";

        protected override IEnumerable<ISetting> Settings()
        {
            return
            [
                new NoSoundsScheme(),

                // Settings > System > Notifications > "Allow notifications to play sounds". The sound scheme
                // doesn't cover toast notifications, which is why No Sounds on its own can still be noisy.
                new RegistryValue(NotificationSettings, "NOC_GLOBAL_SETTING_ALLOW_NOTIFICATION_SOUND", 0),

                // Unchecking "Play Windows Startup sound" in the Sound control panel sets both of these.
                new RegistryValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Authentication\LogonUI\BootAnimation", "DisableStartupSound", 1),
                new RegistryValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\EditionOverrides", "UserSetting_DisableStartupSound", 1),
            ];
        }

        /// <summary>
        /// Selects the built-in No Sounds scheme (.None), matching what the Sound control panel does: it sets the
        /// active scheme to .None and clears .Current (and writes an empty .None entry) for every event shown in the
        /// control panel, leaving events marked ExcludeFromCPL (such as alarms and ringtones) alone.
        /// </summary>
        internal sealed class NoSoundsScheme : ISetting
        {
            private const string Scheme = ".None";

            private readonly string appEvents;
            private string Schemes => appEvents + @"\Schemes";
            private string EventLabels => appEvents + @"\EventLabels";

            public NoSoundsScheme(string appEvents = "AppEvents")
            {
                this.appEvents = appEvents;
            }

            public bool IsApplied()
            {
                using (RegistryKey schemes = Registry.CurrentUser.OpenSubKey(Schemes))
                {
                    if (schemes == null)
                    {
                        return true;
                    }

                    // The scheme is a key name, so it isn't case-sensitive.
                    if (!string.Equals(schemes.GetValue("") as string, Scheme, StringComparison.OrdinalIgnoreCase))
                    {
                        return false;
                    }
                }

                foreach (RegistryKey eventKey in SchemeEvents(writable: false))
                {
                    using (eventKey)
                    {
                        if (Sound(eventKey, ".Current").Length != 0 || Sound(eventKey, Scheme).Length != 0)
                        {
                            return false;
                        }
                    }
                }

                return true;
            }

            public void Apply()
            {
                Registry.SetValue(@"HKEY_CURRENT_USER\" + Schemes, "", Scheme, RegistryValueKind.String);

                foreach (RegistryKey eventKey in SchemeEvents(writable: true))
                {
                    using (eventKey)
                    {
                        using RegistryKey none = eventKey.CreateSubKey(Scheme);
                        none.SetValue("", "", RegistryValueKind.String);

                        using RegistryKey current = eventKey.CreateSubKey(".Current");
                        current.SetValue("", "", RegistryValueKind.String);
                    }
                }
            }

            private static string Sound(RegistryKey eventKey, string scheme)
            {
                using RegistryKey sound = eventKey.OpenSubKey(scheme);
                return sound?.GetValue("") as string ?? "";
            }

            /// <summary>
            /// Opens AppEvents\Schemes\Apps\{app}\{event} for each event shown in the Sound control panel, skipping
            /// events excluded from it via EventLabels\{event}\ExcludeFromCPL. The caller disposes the keys.
            /// </summary>
            private IEnumerable<RegistryKey> SchemeEvents(bool writable)
            {
                using RegistryKey apps = Registry.CurrentUser.OpenSubKey(Schemes + @"\Apps");
                if (apps == null)
                {
                    yield break;
                }

                using RegistryKey labels = Registry.CurrentUser.OpenSubKey(EventLabels);

                foreach (string app in apps.GetSubKeyNames())
                {
                    using RegistryKey appKey = apps.OpenSubKey(app);
                    if (appKey == null)
                    {
                        continue;
                    }

                    foreach (string eventName in appKey.GetSubKeyNames())
                    {
                        if (IsExcludedFromControlPanel(labels, eventName))
                        {
                            continue;
                        }

                        RegistryKey eventKey = appKey.OpenSubKey(eventName, writable);
                        if (eventKey != null)
                        {
                            yield return eventKey;
                        }
                    }
                }
            }

            private static bool IsExcludedFromControlPanel(RegistryKey labels, string eventName)
            {
                if (labels == null)
                {
                    return false;
                }

                using RegistryKey label = labels.OpenSubKey(eventName);
                return label?.GetValue("ExcludeFromCPL") is int exclude && exclude != 0;
            }

            public override string ToString()
            {
                return "Sound scheme is No Sounds";
            }
        }
    }
}
