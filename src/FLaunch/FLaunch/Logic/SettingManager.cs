using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using static FLaunch.Logic.CommonConst;

namespace FLaunch.Logic
{
    /// <summary>
    /// Setting ReadWrite (JSON)
    /// </summary>
    internal class SettingManager
    {
        /// <summary>
        /// Load
        /// </summary>
        /// <returns>LoadedSetting (null if not found or corrupt)</returns>
        internal AppSettings Load()
        {
            if (!File.Exists(SettingFileFullPath)) { return null; }
            try
            {
                using (var fs = new FileStream(SettingFileFullPath, FileMode.Open, FileAccess.Read))
                {
                    return new DataContractJsonSerializer(typeof(AppSettings)).ReadObject(fs) as AppSettings;
                }
            }
            catch (SerializationException)
            {
                return null; //corrupt file -> use default
            }
        }

        /// <summary>
        /// Write
        /// </summary>
        /// <param name="setting">value</param>
        /// <returns>result</returns>
        internal bool Save(AppSettings setting)
        {
            using (var fs = new FileStream(SettingFileFullPath, FileMode.Create, FileAccess.Write))
            {
                new DataContractJsonSerializer(typeof(AppSettings)).WriteObject(fs, setting);
            }
            return true;
        }
    }
}
