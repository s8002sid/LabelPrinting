using System;
using System.Configuration;
using System.IO;

namespace ExcelMaintenance
{
    internal static class MaintenanceSettings
    {
        internal static string ReadPassword()
        {
            return ReadPassword(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "VTExcelMaintainance.local.config"));
        }

        internal static string ReadPassword(string path)
        {
            if (!File.Exists(path))
                throw new FileNotFoundException("The fixed worksheet password configuration is missing. Copy VTExcelMaintainance.local.config beside the executable.", path);
            ExeConfigurationFileMap map = new ExeConfigurationFileMap();
            map.ExeConfigFilename = path;
            Configuration configuration = ConfigurationManager.OpenMappedExeConfiguration(map, ConfigurationUserLevel.None);
            KeyValueConfigurationElement setting = configuration.AppSettings.Settings["SheetPassword"];
            if (setting == null || String.IsNullOrEmpty(setting.Value))
                throw new ConfigurationErrorsException("The local configuration must contain a nonempty SheetPassword setting.");
            return setting.Value;
        }
    }
}
