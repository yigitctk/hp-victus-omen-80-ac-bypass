using System;
using System.IO;
using System.Runtime.Serialization.Json;
using System.Text;

namespace VictusBattery.Core
{
    public sealed class ConfigAndStateStore
    {
        public const string DataDir = @"C:\ProgramData\VictusPilLimiter";
        public const string InstallDir = @"C:\Program Files\VictusPilLimiter";
        public const string PipeName = "VictusPilLimiterPipe";
        public const string ServiceName = "VictusPilLimiterSvc";

        private const string ConfigFileName = "config.json";
        private const string StateFileName = "state.json";
        private const string StatusFileName = "status.json";
        private const string LogFileName = "service.log";
        private const long MaxLogBytes = 1048576L;

        private readonly string _baseDir;
        private readonly object _fileLock;
        private readonly object _logLock;

        public ConfigAndStateStore()
            : this(DataDir)
        {
        }

        public ConfigAndStateStore(string baseDir)
        {
            _baseDir = string.IsNullOrEmpty(baseDir) ? DataDir : baseDir;
            _fileLock = new object();
            _logLock = new object();
        }

        public string BaseDir
        {
            get { return _baseDir; }
        }

        public LimiterConfig LoadConfig()
        {
            string path = Path.Combine(_baseDir, ConfigFileName);
            try
            {
                string json;
                lock (_fileLock)
                {
                    if (!File.Exists(path))
                    {
                        return new LimiterConfig();
                    }
                    json = File.ReadAllText(path, Encoding.UTF8);
                }
                LimiterConfig cfg = FromJson<LimiterConfig>(json);
                if (cfg == null)
                {
                    return new LimiterConfig();
                }
                cfg.ValidateOrThrow();
                return cfg;
            }
            catch
            {
                return new LimiterConfig();
            }
        }

        public void SaveConfig(LimiterConfig config)
        {
            if (config == null)
            {
                throw new ArgumentNullException("config");
            }
            config.ValidateOrThrow();
            string path = Path.Combine(_baseDir, ConfigFileName);
            WriteAtomicText(path, ToJson(config));
        }

        public PersistedState LoadState()
        {
            string path = Path.Combine(_baseDir, StateFileName);
            try
            {
                string json;
                lock (_fileLock)
                {
                    if (!File.Exists(path))
                    {
                        return new PersistedState();
                    }
                    json = File.ReadAllText(path, Encoding.UTF8);
                }
                PersistedState state = FromJson<PersistedState>(json);
                return state != null ? state : new PersistedState();
            }
            catch
            {
                return new PersistedState();
            }
        }

        public void SaveState(PersistedState state)
        {
            if (state == null)
            {
                throw new ArgumentNullException("state");
            }
            string path = Path.Combine(_baseDir, StateFileName);
            WriteAtomicText(path, ToJson(state));
        }

        public void SaveStatus(LimiterStatus status)
        {
            if (status == null)
            {
                throw new ArgumentNullException("status");
            }
            string path = Path.Combine(_baseDir, StatusFileName);
            WriteAtomicText(path, ToJson(status));
        }

        public LimiterStatus LoadStatus()
        {
            string path = Path.Combine(_baseDir, StatusFileName);
            try
            {
                string json;
                lock (_fileLock)
                {
                    if (!File.Exists(path))
                    {
                        return null;
                    }
                    json = File.ReadAllText(path, Encoding.UTF8);
                }
                return FromJson<LimiterStatus>(json);
            }
            catch
            {
                return null;
            }
        }

        public void AppendLog(string message)
        {
            lock (_logLock)
            {
                try
                {
                    Directory.CreateDirectory(_baseDir);
                    string logPath = Path.Combine(_baseDir, LogFileName);
                    FileInfo info = new FileInfo(logPath);
                    if (info.Exists && info.Length > MaxLogBytes)
                    {
                        string backupPath = logPath + ".old";
                        if (File.Exists(backupPath))
                        {
                            File.Delete(backupPath);
                        }
                        File.Move(logPath, backupPath);
                    }

                    string line = string.Format(
                        "[{0:yyyy-MM-dd HH:mm:ss.fff}] {1}{2}",
                        DateTime.Now,
                        message ?? string.Empty,
                        Environment.NewLine);

                    File.AppendAllText(logPath, line, new UTF8Encoding(false));
                }
                catch
                {
                    // Logging must never crash the service
                }
            }
        }

        public static string ToJson<T>(T obj)
        {
            DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(T));
            using (MemoryStream ms = new MemoryStream())
            {
                serializer.WriteObject(ms, obj);
                return Encoding.UTF8.GetString(ms.ToArray());
            }
        }

        public static T FromJson<T>(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return default(T);
            }
            DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(T));
            byte[] bytes = Encoding.UTF8.GetBytes(json);
            using (MemoryStream ms = new MemoryStream(bytes))
            {
                object obj = serializer.ReadObject(ms);
                return obj != null ? (T)obj : default(T);
            }
        }

        private void WriteAtomicText(string targetPath, string content)
        {
            lock (_fileLock)
            {
                Directory.CreateDirectory(_baseDir);
                string tempPath = targetPath + ".tmp." + Guid.NewGuid().ToString("N");
                try
                {
                    File.WriteAllText(tempPath, content, new UTF8Encoding(false));
                    if (File.Exists(targetPath))
                    {
                        try
                        {
                            File.Replace(tempPath, targetPath, null);
                        }
                        catch
                        {
                            File.Copy(tempPath, targetPath, true);
                            File.Delete(tempPath);
                        }
                    }
                    else
                    {
                        File.Move(tempPath, targetPath);
                    }
                }
                finally
                {
                    if (File.Exists(tempPath))
                    {
                        try
                        {
                            File.Delete(tempPath);
                        }
                        catch
                        {
                        }
                    }
                }
            }
        }
    }
}
