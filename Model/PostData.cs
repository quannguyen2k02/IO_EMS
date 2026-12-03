using CsvHelper;
using CsvHelper.Configuration;
using IOMotion.Helper;
using System.Globalization;
using System.Linq;
using System.Reflection;   // thêm cho reflection
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace IOMotion.Model
{
    public static class PostData
    {
        // Helper chuyển null string thành ""
        private static void ConvertNullStringToEmpty<T>(IEnumerable<T> items)
        {
            if (items == null) return;
            var properties = typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance)
                                      .Where(p => p.PropertyType == typeof(string) && p.CanWrite);

            foreach (var item in items)
            {
                if (item == null) continue;
                foreach (var prop in properties)
                {
                    var val = prop.GetValue(item) as string;
                    if (val == null)
                    {
                        prop.SetValue(item, string.Empty);
                    }
                }
            }
        }

        private static CsvConfiguration GetConfigWithLogging(bool hasHeader)
        {
            return new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                HasHeaderRecord = hasHeader,
                HeaderValidated = null, // không kiểm tra header để tránh lỗi khi thiếu cột
                MissingFieldFound = args =>
                {
                    string names = (args.HeaderNames != null && args.HeaderNames.Any())
                        ? string.Join(", ", args.HeaderNames)
                        : $"cột {args.Index}";
                    Console.WriteLine($"⚠️ Thiếu dữ liệu cho {names}");
                    Logger.LogError($"Thiếu dữ liệu cho {names}");
                },
                BadDataFound = args =>
                {
                    Console.WriteLine($"⚠️ Dòng lỗi: {args.RawRecord}");
                    Logger.LogError($"Dòng lỗi: {args.RawRecord}");
                }
            };
        }
        private static bool FirstLineContainsChinese(string csvFilePath)
        {
            using var fileStream = new FileStream(
                csvFilePath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.ReadWrite);

            using var reader = new StreamReader(
                fileStream,
                Encoding.GetEncoding("GB2312"));

            string? line;

            while ((line = reader.ReadLine()) != null)
            {
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                return ContainsChineseCharacters(line);
            }

            return false;
        }

        private static bool ContainsChineseCharacters(string text)
        {
            return Regex.IsMatch(
                text,
                @"[\u3400-\u4DBF\u4E00-\u9FFF\uF900-\uFAFF]");
        }


        public static void SendMotionPoints(string csvFilePath, string modelName, int ioId, HttpClient httpClient)
        {
            try
            {
                Console.WriteLine($"📤 Đọc file: {csvFilePath} (Model: {modelName})");
                Logger.Log($"Read file: {csvFilePath} (Model): {modelName}");

                var config = GetConfigWithLogging(hasHeader: true);

                List<IOMotionDTO> motionPoints;
                using (var fileStream = new FileStream(csvFilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var reader = new StreamReader(fileStream, Encoding.GetEncoding("GB2312")))
                using (var csv = new CsvReader(reader, config))
                {
                    csv.Context.RegisterClassMap<MotionMap>();
                    motionPoints = csv.GetRecords<IOMotionDTO>().ToList();
                }

                // Chuyển tất cả null string thành "" (do thiếu cột)
                ConvertNullStringToEmpty(motionPoints);

                if (motionPoints.Count == 0)
                {
                    Console.WriteLine($"⚠️ File {csvFilePath} không có dữ liệu.");
                    Logger.Log($"File {csvFilePath} has not data.");
                    return;
                }

                var request = new IOMotionRequest
                {
                    IOId = ioId,
                    ModelName = modelName,
                    MotionPoints = motionPoints
                };

                string json = JsonSerializer.Serialize(request, new JsonSerializerOptions { WriteIndented = true });
                var content = new StringContent(json, Encoding.UTF8, "application/json");
                HttpResponseMessage response = httpClient.PostAsync("/api/IO/Add-MotionPoints", content).Result;

                string responseBody = response.Content.ReadAsStringAsync().Result;
                Console.WriteLine($"✅ [{modelName}] Status: {response.StatusCode}");
                Logger.Log($"[{modelName}] Status: {response.StatusCode}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Lỗi khi xử lý {csvFilePath}: {ex.Message}");
                Logger.LogError($"Error when handling {csvFilePath}:{ex.Message}");
            }
        }

        public static void SendOffsets(string csvFilePath, string modelName, int ioId, HttpClient httpClient)
        {
            try
            {
                Console.WriteLine($"📤 Đọc file offset: {csvFilePath} (Model: {modelName})");
                Logger.Log($"Read file offset: {csvFilePath} (Model: {modelName})");

                var config = GetConfigWithLogging(hasHeader: true);

                List<OffsetDTO> offsets;
                using (var fileStream = new FileStream(csvFilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var reader = new StreamReader(fileStream, Encoding.GetEncoding("GB2312")))
                using (var csv = new CsvReader(reader, config))
                {
                    csv.Context.RegisterClassMap<OffsetMap>();
                    offsets = csv.GetRecords<OffsetDTO>().ToList();
                }

                ConvertNullStringToEmpty(offsets);

                if (offsets.Count == 0)
                {
                    Console.WriteLine($"⚠️ File offset {csvFilePath} không có dữ liệu.");
                    Logger.Log($" File offset {csvFilePath} has not data.");
                    return;
                }

                var request = new OffsetsRequest
                {
                    IOId = ioId,
                    ModelName = modelName,
                    Offsets = offsets
                };

                string json = JsonSerializer.Serialize(request, new JsonSerializerOptions { WriteIndented = true });
                var content = new StringContent(json, Encoding.UTF8, "application/json");
                HttpResponseMessage response = httpClient.PostAsync("/api/IO/Add-Offset", content).Result;

                string responseBody = response.Content.ReadAsStringAsync().Result;
                Console.WriteLine($"✅ [{modelName} Offset] Status: {response.StatusCode}");
                Logger.Log($"[{modelName} Offset] Status: {response.StatusCode}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Lỗi khi xử lý offset {csvFilePath}: {ex.Message}");
                Logger.LogError($"Error when handling  {csvFilePath}: {ex.Message}");
            }
        }

        public static void SendPressure(string csvFilePath, string modelName, int ioId, HttpClient httpClient)
        {
            try
            {
                Console.WriteLine($"📤 Đọc file pressure: {csvFilePath} (Model: {modelName})");
                Logger.Log($"Read file pressure: {csvFilePath} (Model: {modelName})");

                var config = GetConfigWithLogging(hasHeader: true);

                List<PressureDTO> pressureItems;
                using (var fileStream = new FileStream(csvFilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var reader = new StreamReader(fileStream, Encoding.GetEncoding("GB2312")))
                using (var csv = new CsvReader(reader, config))
                {
                    csv.Context.RegisterClassMap<PressureMap>();
                    pressureItems = csv.GetRecords<PressureDTO>().ToList();
                }

                ConvertNullStringToEmpty(pressureItems);

                if (pressureItems.Count == 0)
                {
                    Console.WriteLine($"⚠️ File pressure {csvFilePath} không có dữ liệu.");
                    Logger.Log($"File pressure {csvFilePath} has not data.");
                    return;
                }

                var request = new PressureRequest
                {
                    IOId = ioId,
                    ModelName = modelName,
                    PressureItems = pressureItems
                };

                string json = JsonSerializer.Serialize(request, new JsonSerializerOptions { WriteIndented = true });
                var content = new StringContent(json, Encoding.UTF8, "application/json");
                HttpResponseMessage response = httpClient.PostAsync("/api/IO/Add-Pressure", content).Result;

                string responseBody = response.Content.ReadAsStringAsync().Result;
                Console.WriteLine($"✅ [{modelName} pressure] Status: {response.StatusCode}");
                Logger.Log($"[{modelName} pressure] Status: {response.StatusCode}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Lỗi khi xử lý pressure {csvFilePath}: {ex.Message}");
                Logger.LogError($"Error when handling pressure {csvFilePath}: {ex.Message}");
            }
        }

        public static void SendConfig(string csvFilePath, string modelName, int ioId, HttpClient httpClient)
        {
            try
            {
                Console.WriteLine($"📤 Đọc file config: {csvFilePath} (Model: {modelName})");
                Logger.Log($"Read file config: {csvFilePath} (Model: {modelName})");

                var config = new CsvConfiguration(CultureInfo.InvariantCulture)
                {
                    HasHeaderRecord = false,
                    MissingFieldFound = args =>
                    {
                        Console.WriteLine($"⚠️ Thiếu dữ liệu tại cột {args.Index}");
                        Logger.LogError($"Thiếu dữ liệu tại cột {args.Index}");
                    },
                    BadDataFound = args =>
                    {
                        Console.WriteLine($"⚠️ Dòng lỗi config: {args.RawRecord}");
                        Logger.LogError($"Error line config: {args.RawRecord}");
                    }
                };

                int columnCount = 0;
                using (var fs = new FileStream(csvFilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var tempReader = new StreamReader(fs, Encoding.GetEncoding("GB2312")))
                using (var tempCsv = new CsvReader(tempReader, config))
                {
                    if (tempCsv.Read())
                    {
                        columnCount = tempCsv.Parser.Record.Length;
                    }
                }

                List<ConfigDTO> configItems;
                using (var fileStream = new FileStream(csvFilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var reader = new StreamReader(fileStream, Encoding.GetEncoding("GB2312")))
                using (var csv = new CsvReader(reader, config))
                {
                    if (columnCount == 11)
                    {
                        csv.Context.RegisterClassMap<ConfigNewMap>();
                        configItems = csv.GetRecords<ConfigDTO>().ToList();

                        int leftCounter = 0, rightCounter = 0;
                        foreach (var item in configItems)
                        {
                            if (item.Station?.Trim().Equals("Left", StringComparison.OrdinalIgnoreCase) == true)
                            {
                                leftCounter++;
                                item.Priority = leftCounter;
                            }
                            else if (item.Station?.Trim().Equals("Right", StringComparison.OrdinalIgnoreCase) == true)
                            {
                                rightCounter++;
                                item.Priority = rightCounter;
                            }
                            else
                            {
                                item.Priority = 0;
                            }
                        }
                    }
                    else
                    {
                        csv.Context.RegisterClassMap<ConfigOldMap>();
                        configItems = csv.GetRecords<ConfigDTO>().ToList();
                    }
                }

                // Chuyển null string thành "" trong configItems
                ConvertNullStringToEmpty(configItems);

                if (configItems.Count == 0)
                {
                    Console.WriteLine($"⚠️ File config {csvFilePath} không có dữ liệu.");
                    Logger.Log($"⚠️ File config {csvFilePath} has not data.");
                    return;
                }

                var request = new ConfigRequest
                {
                    IOId = ioId,
                    ModelName = modelName,
                    IOConfigs = configItems
                };

                string json = JsonSerializer.Serialize(request, new JsonSerializerOptions { WriteIndented = true });
                var content = new StringContent(json, Encoding.UTF8, "application/json");
                HttpResponseMessage response = httpClient.PostAsync("/api/IO/Add-Config", content).Result;

                string responseBody = response.Content.ReadAsStringAsync().Result;
                Console.WriteLine($"✅ [{modelName} config] Status: {response.StatusCode}");
                Logger.Log($"[{modelName} config] Status: {response.StatusCode}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Lỗi khi xử lý config {csvFilePath}: {ex.Message}");
                Logger.LogError($"Error when handling config {csvFilePath}: {ex.Message}");
            }
        }
        public static void SendPort(string csvFilePath, int ioId, HttpClient httpClient)
        {
            try
            {
                Console.WriteLine($"📤 Đọc file port: {csvFilePath}");
                Logger.Log($"Read file port: {csvFilePath}");
                bool hasHeader = FirstLineContainsChinese(csvFilePath);
                var config = GetConfigWithLogging(hasHeader: hasHeader);

                List<PlugItemDTO> plugItems;
                using (var fileStream = new FileStream(csvFilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var reader = new StreamReader(fileStream, Encoding.GetEncoding("GB2312")))
                using (var csv = new CsvReader(reader, config))
                {
                    csv.Context.RegisterClassMap<PlugItemMap>();
                    plugItems = csv.GetRecords<PlugItemDTO>().ToList();
                }

                ConvertNullStringToEmpty(plugItems);

                if (plugItems.Count == 0)
                {
                    Console.WriteLine($"⚠️ File port {csvFilePath} không có dữ liệu.");
                    Logger.Log($"File port {csvFilePath} has not data.");
                    return;
                }

                var request = new PortRequest
                {
                    IOId = ioId,
                    PlugItems = plugItems
                };

                string json = JsonSerializer.Serialize(request, new JsonSerializerOptions { WriteIndented = true });
                var content = new StringContent(json, Encoding.UTF8, "application/json");
                HttpResponseMessage response = httpClient.PutAsync("/api/IO/Update-Port", content).Result;

                string responseBody = response.Content.ReadAsStringAsync().Result;
                Console.WriteLine($"✅ [port] Status: {response.StatusCode}");
                Logger.Log($"✅ [port] Status: {response.StatusCode}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Lỗi khi xử lý port {csvFilePath}: {ex.Message}");
                Logger.LogError($"Error when handling port {csvFilePath}: {ex.Message}");
            }
        }
        public static void SendVccd(string csvFilePath, int ioId, HttpClient httpClient)
        {
            try
            {
                Console.WriteLine($"📤 Đọc file V_CCD: {csvFilePath}");
                Logger.Log($"Read file V_CCD: {csvFilePath}");

                // File V_CCD.csv không có dòng header: module,camera,exposureTime
                var config = GetConfigWithLogging(hasHeader: false);

                List<VccdDTO> vccds;
                using (var fileStream = new FileStream(csvFilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var reader = new StreamReader(fileStream, Encoding.GetEncoding("GB2312")))
                using (var csv = new CsvReader(reader, config))
                {
                    csv.Context.RegisterClassMap<VccdMap>();
                    vccds = csv.GetRecords<VccdDTO>().ToList();
                }

                ConvertNullStringToEmpty(vccds);

                if (vccds.Count == 0)
                {
                    Console.WriteLine($"⚠️ File V_CCD {csvFilePath} không có dữ liệu.");
                    Logger.Log($"File V_CCD {csvFilePath} has not data.");
                    return;
                }

                vccds.ForEach(item => item.IOId = ioId);

                var request = new VccdRequest
                {
                    IOId = ioId,
                    Vccds = vccds
                };

                string json = JsonSerializer.Serialize(request, new JsonSerializerOptions { WriteIndented = true });
                var content = new StringContent(json, Encoding.UTF8, "application/json");
                HttpResponseMessage response = httpClient.PutAsync("/api/IO/Update-Vccd", content).Result;

                string responseBody = response.Content.ReadAsStringAsync().Result;
                if (!response.IsSuccessStatusCode)
                {
                    Console.WriteLine($"❌ [vccd] Status: {response.StatusCode}, Response: {responseBody}");
                    Logger.LogError($"[vccd] Status: {response.StatusCode}, Body: {responseBody}");
                }
                else
                {
                    Console.WriteLine($"✅ [vccd] Status: {response.StatusCode}, Records: {vccds.Count}");
                    Logger.Log($"[vccd] Status: {response.StatusCode}, Records: {vccds.Count}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Lỗi khi xử lý V_CCD {csvFilePath}: {ex.Message}");
                Logger.LogError($"Error when handling V_CCD {csvFilePath}: {ex.Message}");
            }
        }

        public static void SendReplaceRecord(string csvFilePath, int ioId, HttpClient httpClient)
        {
            try
            {
                Console.WriteLine($"📤 Đọc file replace record: {csvFilePath}");
                Logger.Log($"Read file replace record: {csvFilePath}");

                bool hasHeader = FirstLineContainsChinese(csvFilePath);
                var config = GetConfigWithLogging(hasHeader: hasHeader);

                List<ReplacementRecordDTO> replacementRecords;
                using (var fileStream = new FileStream(csvFilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var reader = new StreamReader(fileStream, Encoding.GetEncoding("GB2312")))
                using (var csv = new CsvReader(reader, config))
                {
                    csv.Context.RegisterClassMap<ReplacementMap>();
                    replacementRecords = csv.GetRecords<ReplacementRecordDTO>().ToList();
                }

                ConvertNullStringToEmpty(replacementRecords);

                if (replacementRecords.Count == 0)
                {
                    Console.WriteLine($"⚠️ File replace record {csvFilePath} không có dữ liệu.");
                    Logger.Log($"File replace record {csvFilePath} has not data.");
                    return;
                }

                // Gán IOId cho từng bản ghi (payload mẫu có ioId ở từng item)
                replacementRecords.ForEach(item => item.IOId = ioId);

                // ═══ FIX #1: serialize TRỰC TIẾP list, KHÔNG bọc trong ReplacementRequest ═══
                string json = JsonSerializer.Serialize(
                    replacementRecords,
                    new JsonSerializerOptions { WriteIndented = true });

                var content = new StringContent(json, Encoding.UTF8, "application/json");

                // ═══ FIX #2 (nhỏ): bỏ dấu '/' cuối — đồng bộ với các endpoint khác ═══
                HttpResponseMessage response = httpClient
                    .PostAsync("/api/IO", content)
                    .Result;

                string responseBody = response.Content.ReadAsStringAsync().Result;

                // ═══ FIX #3: kiểm tra status code, log đúng tên [replace record] ═══
                if (!response.IsSuccessStatusCode)
                {
                    Console.WriteLine($"❌ [replace record] Status: {response.StatusCode}");
                    Console.WriteLine($"   Request body: {json}");
                    Console.WriteLine($"   Response: {responseBody}");
                    Logger.LogError(
                        $"[replace record] Status: {response.StatusCode}, Body: {responseBody}");
                }
                else
                {
                    Console.WriteLine($"✅ [replace record] Status: {response.StatusCode}");
                    Console.WriteLine($"   Records: {replacementRecords.Count}, Response: {responseBody}");
                    Logger.Log(
                        $"[replace record] Status: {response.StatusCode}, Records: {replacementRecords.Count}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Lỗi khi xử lý replace record {csvFilePath}: {ex.Message}");
                Logger.LogError($"Error when handling replace record {csvFilePath}: {ex.Message}");
            }
        }

    }
}


