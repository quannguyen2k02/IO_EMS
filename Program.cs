
using CsvHelper.Configuration;
using IOMotion.Helper;
using IOMotion.Model;
using System.Configuration;
using System.Net.Http.Headers;
using System.Text;

namespace IOMotion
{
    public sealed class MotionMap : ClassMap<IOMotionDTO>
    {
        public MotionMap()
        {
            Map(m => m.MotionPointsName).Name("Points");
            Map(m => m.LeftX).Name("左X轴");
            Map(m => m.LeftY).Name("左Y轴");
            Map(m => m.LeftZ).Name("左Z轴");
            Map(m => m.RightX).Name("右X轴");
            Map(m => m.RightY).Name("右Y轴");
            Map(m => m.RightZ).Name("右Z轴");
            Map(m => m.BackX).Name("后X轴");
            Map(m => m.BackY).Name("后Y轴");
            Map(m => m.BackZ).Name("后Z轴");
            Map(m => m.HoldX).Name("HoldX轴");
            Map(m => m.HoldY).Name("HoldY轴");
            Map(m => m.HoldZ).Name("HoldZ轴");
            Map(m => m.TransY).Name("移栽Y轴");
            Map(m => m.MaxVel).Name("MaxVel");
        }
    }

    public sealed class OffsetMap : ClassMap<OffsetDTO>
    {
        public OffsetMap()
        {
            Map(m => m.Module).Name("模组");
            Map(m => m.Port).Name("接口配置");
            Map(m => m.X_Axis_Insertion).Name("X轴插入深度");
            Map(m => m.Y_Axis_Insertion).Name("Y轴向前");
            Map(m => m.Z_Axis_Insertion).Name("Z轴向上");
        }
    }

    public sealed class PressureMap : ClassMap<PressureDTO>
    {
        public PressureMap()
        {
            Map(m => m.Port).Name("接口");
            Map(m => m.Pressure).Name("压力保护");
        }
    }

    public sealed class ConfigNewMap : ClassMap<ConfigDTO>
    {
        public ConfigNewMap()
        {
            Map(m => m.Station).Index(0);
            Map(m => m.Cylinder).Index(1);
            Map(m => m.Port).Index(2);
            Map(m => m.Retest).Index(3);
            Map(m => m.Template).Index(4);
            Map(m => m.LightSource1).Index(5);
            Map(m => m.LightSource2).Index(6);
            Map(m => m.PortNo).Index(7);
            Map(m => m.TestPosition).Index(10);
        }
    }

    public sealed class ConfigOldMap : ClassMap<ConfigDTO>
    {
        public ConfigOldMap()
        {
            Map(m => m.Station).Index(0);
            Map(m => m.Cylinder).Index(1);
            Map(m => m.Port).Index(2);
            Map(m => m.Priority).Index(3);
            Map(m => m.Template).Index(4);
            Map(m => m.LightSource1).Index(5);
            Map(m => m.Retest).Index(6);
            Map(m => m.PortNo).Index(7);
            Map(m => m.TestPosition).Index(8);
        }
    }

    public sealed class PlugItemMap : ClassMap<PlugItemDTO>
    {
        public PlugItemMap()
        {
            Map(m => m.Module).Index(0);
            Map(m => m.Port).Index(1);
            Map(m => m.Limited).Index(2);
            Map(m => m.Actual).Index(3);
            Map(m => m.Warning).Index(4);
        }
    }

    // ClassMap cho V_CCD.csv (không có header: module, camera, exposureTime)
    public sealed class VccdMap : ClassMap<VccdDTO>
    {
        public VccdMap()
        {
            Map(m => m.Module).Index(0);
            Map(m => m.Camera).Index(1);
            Map(m => m.ExposureTime).Index(2);
        }
    }

    // ─── NEW ─── ClassMap cho file 修改动作记录.csv
    public sealed class ReplacementMap : ClassMap<ReplacementRecordDTO>
    {
        public ReplacementMap()
        {
            Map(m => m.IOName).Name("线体");
            Map(m => m.Port).Name("项目");
            Map(m => m.MaxSpec).Name("Spec标准");
            Map(m => m.Spec).Name("实际值") ;

            // Format trong CSV mẫu: 20261023_150311 (không có ':')
            // Nếu file thực tế có ':' → đổi sang FlexibleDateConverter (xem hướng dẫn).
            Map(m => m.ReplaceDate)
                .Name("更换Date")
                .TypeConverterOption.Format("yyyyMMdd_HH:mm:ss");

            Map(m => m.EmployeeName).Name("人员姓名");
            Map(m => m.EmployeeCode).Name("人员ID");

            // 序号 → không map
        }
    }
    // ─── END NEW ───

    public class FileWatcherWithDebounce : IDisposable
    {
        private readonly FileSystemWatcher _watcher;
        private readonly Action<string> _onChanged;
        private readonly int _debounceMilliseconds;
        private readonly string _targetFileName;

        private Timer? _timer;
        private string? _lastChangedFile;

        public FileWatcherWithDebounce(
            string filePath,
            Action<string> onChanged,
            int debounceMs = 2000)
        {
            _onChanged = onChanged;
            _debounceMilliseconds = debounceMs;

            var directory = Path.GetDirectoryName(filePath);

            if (string.IsNullOrWhiteSpace(directory))
            {
                throw new ArgumentException(
                    $"Đường dẫn file không hợp lệ: {filePath}");
            }

            _targetFileName = Path.GetFileName(filePath);

            _watcher = new FileSystemWatcher(
                directory,
                _targetFileName)
            {
                NotifyFilter =
                    NotifyFilters.LastWrite |
                    NotifyFilters.FileName |
                    NotifyFilters.Size,
                EnableRaisingEvents = true
            };

            _watcher.Changed += OnFileChanged;
            _watcher.Created += OnFileChanged;
            _watcher.Renamed += OnRenamed;
        }

        private void OnFileChanged(
            object sender,
            FileSystemEventArgs e)
        {
            _timer?.Dispose();

            _lastChangedFile = e.FullPath;

            _timer = new Timer(
                _ =>
                {
                    try
                    {
                        if (!string.IsNullOrWhiteSpace(_lastChangedFile))
                        {
                            _onChanged?.Invoke(_lastChangedFile);
                        }
                    }
                    catch (Exception ex)
                    {
                        Logger.LogError(
                            $"File watcher error: {ex}");
                    }
                },
                null,
                _debounceMilliseconds,
                Timeout.Infinite);
        }

        private void OnRenamed(
            object sender,
            RenamedEventArgs e)
        {
            if (Path.GetFileName(e.FullPath)
                .Equals(
                    _targetFileName,
                    StringComparison.OrdinalIgnoreCase))
            {
                OnFileChanged(sender, e);
            }
        }

        public void Dispose()
        {
            _watcher.EnableRaisingEvents = false;

            _watcher.Changed -= OnFileChanged;
            _watcher.Created -= OnFileChanged;
            _watcher.Renamed -= OnRenamed;

            _watcher.Dispose();

            _timer?.Dispose();
        }
    }

    public class Program
    {
        private static readonly HttpClient _httpClient = new();

        private static readonly string _apiBaseUrl;
        private static readonly int _ioId;
        private static readonly string _productPath;
        private static readonly string _autoPost;
        private static readonly string _configPath;
        private static readonly int _portPostIntervalHours;

        static Program()
        {
            Console.OutputEncoding = Encoding.UTF8;

            // Chỉ nên dùng trong môi trường nội bộ/dev.
            // Không nên bỏ qua SSL trong production.
            System.Net.ServicePointManager
                .ServerCertificateValidationCallback +=
                (sender, cert, chain, sslPolicyErrors) => true;

            _ioId = int.TryParse(
                ConfigurationManager.AppSettings["ioId"],
                out var ioId)
                    ? ioId
                    : 0;

            _apiBaseUrl =
                ConfigurationManager.AppSettings["ApiBaseUrl"]
                ?? "http://10.69.230.66:8088";

            _productPath =
                ConfigurationManager.AppSettings["ProductPath"]
                ?? @"D:\Product";

            _autoPost =
                ConfigurationManager.AppSettings["AutoPost"]
                ?? "False";

            _configPath =
                ConfigurationManager.AppSettings["ConfigPath"]
                ?? @"E:\Config";

            _portPostIntervalHours =
                int.TryParse(
                    ConfigurationManager.AppSettings[
                        "PortPostIntervalHours"],
                    out var interval)
                        ? Math.Max(interval, 1)
                        : 2;

            _httpClient.BaseAddress = new Uri(_apiBaseUrl);

            _httpClient.DefaultRequestHeaders.Accept.Add(
                new MediaTypeWithQualityHeaderValue(
                    "application/json"));
        }

        public static async Task Main(string[] args)
        {
            var watchers =
                new List<FileWatcherWithDebounce>();

            using var cancellationTokenSource =
                new CancellationTokenSource();

            Task? portPostTask = null;

            try
            {
                Logger.Log("Start program!");

                string baseDir =
                    AppDomain.CurrentDomain.BaseDirectory;

                string modelFilePath =
                    Path.Combine(baseDir, "Model.txt");

                if (!File.Exists(modelFilePath))
                {
                    Logger.LogError(
                        "Can't find Model.txt");

                    Console.WriteLine(
                        "❌ Không tìm thấy Model.txt");

                    return;
                }

                string modelContent =
                    File.ReadAllText(
                        modelFilePath,
                        Encoding.UTF8);

                string[] modelNames =
                    modelContent
                        .Split(',')
                        .Select(s => s.Trim())
                        .Where(s => !string.IsNullOrEmpty(s))
                        .ToArray();

                if (modelNames.Length == 0)
                {
                    Console.WriteLine(
                        "❌ Model.txt không có tên model nào.");

                    Logger.LogError(
                        "Model.txt has not any model");

                    return;
                }

                Console.WriteLine(
                    $"📋 Models: {string.Join(", ", modelNames)}");

                Logger.Log(
                    $"Model: {string.Join(", ", modelNames)}");

                Encoding.RegisterProvider(
                    CodePagesEncodingProvider.Instance);

                bool autoPost =
                    _autoPost.Equals(
                        "true",
                        StringComparison.OrdinalIgnoreCase);

                foreach (var model in modelNames)
                {
                    string motionPath =
                        Path.Combine(
                            _productPath,
                            model,
                            "MotionPoints.csv");

                    string offsetPath =
                        Path.Combine(
                            _productPath,
                            model,
                            "接口补偿.csv");

                    string pressurePath =
                        Path.Combine(
                            _productPath,
                            model,
                            "压力设置.csv");

                    string configPath =
                        Path.Combine(
                            _productPath,
                            model,
                            "测试项.csv");

                    // MotionPoints
                    if (File.Exists(motionPath))
                    {
                        if (autoPost)
                        {
                            Console.WriteLine(
                                $"Post [{model}], motionpoint: {motionPath}");

                            Logger.Log(
                                $"Post [{model}], motionpoint: {motionPath}");

                            PostData.SendMotionPoints(
                                motionPath,
                                model,
                                _ioId,
                                _httpClient);
                        }

                        Logger.Log(
                            $"Watching MotionPoints: {motionPath}");

                        var watcherMotion =
                            new FileWatcherWithDebounce(
                                motionPath,
                                filePath =>
                                {
                                    PostData.SendMotionPoints(
                                        filePath,
                                        model,
                                        _ioId,
                                        _httpClient);
                                },
                                debounceMs: 3000);

                        watchers.Add(watcherMotion);
                    }
                    else
                    {
                        Console.WriteLine(
                            $"⚠️ Không tìm thấy MotionPoints.csv: {motionPath}");

                        Logger.LogError(
                            $"Can not find MotionPoints.csv: {motionPath}");
                    }

                    // Offset
                    if (File.Exists(offsetPath))
                    {
                        if (autoPost)
                        {
                            Console.WriteLine(
                                $"Post [{model}], offset: {offsetPath}");

                            Logger.Log(
                                $"Post [{model}], offset: {offsetPath}");

                            PostData.SendOffsets(
                                offsetPath,
                                model,
                                _ioId,
                                _httpClient);
                        }

                        Logger.Log(
                            $"Watching Offset: {offsetPath}");

                        var watcherOffset =
                            new FileWatcherWithDebounce(
                                offsetPath,
                                filePath =>
                                {
                                    PostData.SendOffsets(
                                        filePath,
                                        model,
                                        _ioId,
                                        _httpClient);
                                },
                                debounceMs: 3000);

                        watchers.Add(watcherOffset);
                    }
                    else
                    {
                        Console.WriteLine(
                            $"⚠️ Không tìm thấy 接口补偿.csv: {offsetPath}");

                        Logger.LogError(
                            $"Can not find 接口补偿.csv: {offsetPath}");
                    }

                    // Pressure
                    if (File.Exists(pressurePath))
                    {
                        if (autoPost)
                        {
                            Console.WriteLine(
                                $"Post [{model}], pressure: {pressurePath}");

                            Logger.Log(
                                $"Post [{model}], pressure: {pressurePath}");

                            PostData.SendPressure(
                                pressurePath,
                                model,
                                _ioId,
                                _httpClient);
                        }

                        Logger.Log(
                            $"Watching Pressure: {pressurePath}");

                        var watcherPressure =
                            new FileWatcherWithDebounce(
                                pressurePath,
                                filePath =>
                                {
                                    PostData.SendPressure(
                                        filePath,
                                        model,
                                        _ioId,
                                        _httpClient);
                                },
                                debounceMs: 3000);

                        watchers.Add(watcherPressure);
                    }
                    else
                    {
                        Console.WriteLine(
                            $"⚠️ Không tìm thấy 压力设置.csv: {pressurePath}");

                        Logger.LogError(
                            $"Can not find 压力设置.csv: {pressurePath}");
                    }

                    // Config
                    if (File.Exists(configPath))
                    {
                        if (autoPost)
                        {
                            Console.WriteLine(
                                $"Post [{model}], config: {configPath}");

                            Logger.Log(
                                $"Post [{model}], config: {configPath}");

                            PostData.SendConfig(
                                configPath,
                                model,
                                _ioId,
                                _httpClient);
                        }

                        Logger.Log(
                            $"Watching Config: {configPath}");

                        var watcherConfig =
                            new FileWatcherWithDebounce(
                                configPath,
                                filePath =>
                                {
                                    PostData.SendConfig(
                                        filePath,
                                        model,
                                        _ioId,
                                        _httpClient);
                                },
                                debounceMs: 3000);

                        watchers.Add(watcherConfig);
                    }
                    else
                    {
                        Console.WriteLine(
                            $"⚠️ Không tìm thấy 测试项.csv: {configPath}");

                        Logger.LogError(
                            $"Can not find 测试项.csv: {configPath}");
                    }
                }

                // ─── NEW ────────────────────────────────────────────────
                // Watch 修改动作记录.csv — nằm trong _configPath,
                // không theo model, không cần ModelName.
                // ────────────────────────────────────────────────────────
                string replacementPath =
                    Path.Combine(
                        _configPath,
                        "修改动作记录.csv");

                if (File.Exists(replacementPath))
                {
                    if (autoPost)
                    {
                        Console.WriteLine(
                            $"Post, replacements: {replacementPath}");

                        Logger.Log(
                            $"Post, replacements: {replacementPath}");

                        PostData.SendReplaceRecord(
                            replacementPath,
                            _ioId,
                            _httpClient);
                    }

                    Logger.Log(
                        $"Watching Replacements: {replacementPath}");

                    var watcherReplacement =
                        new FileWatcherWithDebounce(
                            replacementPath,
                            filePath =>
                            {
                                PostData.SendReplaceRecord(
                                    filePath,
                                    _ioId,
                                    _httpClient);
                            },
                            debounceMs: 3000);

                    watchers.Add(watcherReplacement);
                }
                else
                {
                    Console.WriteLine(
                        $"⚠️ Không tìm thấy 修改动作记录.csv: {replacementPath}");

                    Logger.LogError(
                        $"Can not find 修改动作记录.csv: {replacementPath}");
                }
                // ─── END NEW ────────────────────────────────────────────

                // Watch V_CCD.csv — nằm trong _configPath, không theo model.
                string vccdPath =
                    Path.Combine(
                        _configPath,
                        "V_CCD.csv");

                if (File.Exists(vccdPath))
                {
                    if (autoPost)
                    {
                        Console.WriteLine(
                            $"Post, vccd: {vccdPath}");

                        Logger.Log(
                            $"Post, vccd: {vccdPath}");

                        PostData.SendVccd(
                            vccdPath,
                            _ioId,
                            _httpClient);
                    }

                    Logger.Log(
                        $"Watching V_CCD: {vccdPath}");

                    var watcherVccd =
                        new FileWatcherWithDebounce(
                            vccdPath,
                            filePath =>
                            {
                                PostData.SendVccd(
                                    filePath,
                                    _ioId,
                                    _httpClient);
                            },
                            debounceMs: 3000);

                    watchers.Add(watcherVccd);
                }
                else
                {
                    Console.WriteLine(
                        $"⚠️ Không tìm thấy V_CCD.csv: {vccdPath}");

                    Logger.LogError(
                        $"Can not find V_CCD.csv: {vccdPath}");
                }

                // Không watch portPath.
                // Chỉ gọi SendPort theo chu kỳ.
                string portPath =
                    Path.Combine(
                        _configPath,
                        "插头使用次数记录.csv");

                portPostTask =
                    RunPortPostLoopAsync(
                        portPath,
                        _ioId,
                        _httpClient,
                        _portPostIntervalHours,
                        autoPost,
                        cancellationTokenSource.Token);

                Console.WriteLine(
                    $"✅ SendPort chạy mỗi {_portPostIntervalHours} giờ.");

                Logger.Log(
                    $"SendPort interval: {_portPostIntervalHours} hour");

                Console.WriteLine(
                    "✅ Đang theo dõi các file CSV...");

                Console.WriteLine(
                    "Nhấn phím bất kỳ để thoát.");

                Logger.Log(
                    "Watching Model files...");

                Console.ReadKey();

                cancellationTokenSource.Cancel();

                foreach (var watcher in watchers)
                {
                    watcher.Dispose();
                }

                if (portPostTask != null)
                {
                    try
                    {
                        await portPostTask;
                    }
                    catch (OperationCanceledException)
                    {
                        // Chương trình được hủy bình thường.
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(
                    $"❌ Lỗi: {ex.Message}");

                Logger.LogError(
                    $"Error: {ex}");
            }
            finally
            {
                foreach (var watcher in watchers)
                {
                    watcher.Dispose();
                }

                cancellationTokenSource.Cancel();
            }
        }

        private static async Task RunPortPostLoopAsync(
            string portPath,
            int ioId,
            HttpClient httpClient,
            int intervalHours,
            bool sendImmediately,
            CancellationToken cancellationToken)
        {
            try
            {
                if (sendImmediately)
                {
                    await SendPortSafelyAsync(
                        portPath,
                        ioId,
                        httpClient,
                        cancellationToken);
                }

                while (!cancellationToken.IsCancellationRequested)
                {
                    await Task.Delay(
                        TimeSpan.FromHours(intervalHours),
                        cancellationToken);

                    await SendPortSafelyAsync(
                        portPath,
                        ioId,
                        httpClient,
                        cancellationToken);
                }
            }
            catch (OperationCanceledException)
            {
                Logger.Log(
                    "Port post loop has been cancelled.");
            }
            catch (Exception ex)
            {
                Logger.LogError(
                    $"Port post loop error: {ex}");
            }
        }

        private static Task SendPortSafelyAsync(
            string portPath,
            int ioId,
            HttpClient httpClient,
            CancellationToken cancellationToken)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                return Task.CompletedTask;
            }

            if (!File.Exists(portPath))
            {
                Console.WriteLine(
                    $"⚠️ Không tìm thấy file Port: {portPath}");

                Logger.LogError(
                    $"Can not find Port file: {portPath}");

                return Task.CompletedTask;
            }

            try
            {
                Console.WriteLine(
                    $"Post Port: {portPath}");

                Logger.Log(
                    $"Post Port: {portPath}");

                PostData.SendPort(
                    portPath,
                    ioId,
                    httpClient);
            }
            catch (Exception ex)
            {
                Console.WriteLine(
                    $"❌ SendPort error: {ex.Message}");

                Logger.LogError(
                    $"SendPort error: {ex}");
            }

            return Task.CompletedTask;
        }
    }
}