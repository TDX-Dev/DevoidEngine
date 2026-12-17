
using StbiSharp;
using System.IO.Compression;
using System.Text.Json;
using Tomlyn;
using Tomlyn.Model;

namespace DevoidSandbox.ModConfigManager
{
    public class ModInfo
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Version { get; set; } = string.Empty;
        public string Loader { get; set; } = string.Empty;

        // Decoded RGBA pixel data.
        public byte[]? Icon { get; set; }
        public int IconWidth { get; set; }
        public int IconHeight { get; set; }

        // Config file paths.
        public string? ClientConfigPath { get; set; }
        public string? ServerConfigPath { get; set; }
        public string? CommonConfigPath { get; set; }
    }

    public static class ModMetadataReader
    {
        private const int PreferredIconSize = 64;
        private const int MaxIconDimension = 64;
        private const long MaxCompressedIconSize = 4 * 1024 * 1024;

        private static readonly HashSet<string> SupportedConfigExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".json",
            ".toml",
            ".json5"
        };

        private static readonly string[] ClientSuffixes =
        {
            "-client", "_client", ".client"
        };

        private static readonly string[] ServerSuffixes =
        {
            "-server", "_server", ".server"
        };

        public static List<ModInfo> GetMods(string installationPath)
        {
            string modsPath = Path.Combine(installationPath, "mods");
            string configPath = Path.Combine(installationPath, "config");

            if (!Directory.Exists(modsPath))
                return [];

            var results = new List<ModInfo>();

            foreach (string jarPath in Directory.EnumerateFiles(modsPath, "*.jar"))
            {
                try
                {
                    using var archive = ZipFile.OpenRead(jarPath);

                    var fabric = archive.GetEntry("fabric.mod.json");
                    var quilt = archive.GetEntry("quilt.mod.json");
                    var forge = archive.GetEntry("META-INF/neoforge.mods.toml")
                        ?? archive.GetEntry("META-INF/mods.toml");

                    List<ModInfo> mods = fabric != null
                        ? ReadFabric(archive, fabric)
                        : quilt != null
                            ? ReadQuilt(archive, quilt)
                            : forge != null
                                ? ReadForge(archive, forge)
                                : [];

                    foreach (var mod in mods)
                    {
                        FindConfigFiles(mod, configPath);
                        results.Add(mod);
                    }
                }
                catch
                {
                    // Skip invalid or unreadable JAR files.
                }
            }

            return results;
        }

        private static List<ModInfo> ReadFabric(ZipArchive archive, ZipArchiveEntry entry)
        {
            using var stream = entry.Open();
            using var json = JsonDocument.Parse(stream);

            var root = json.RootElement;

            var id = GetJsonString(root, "id");
            var name = GetJsonString(root, "name");
            var version = GetJsonString(root, "version");

            if (string.IsNullOrWhiteSpace(id))
                return [];

            var iconPath = GetJsonIconPath(root, "icon");
            var (data, width, height) = ReadIcon(archive, iconPath);

            return
            [
                new ModInfo
                {
                    Id = id,
                    Name = name ?? id,
                    Version = version ?? string.Empty,
                    Loader = "Fabric",
                    Icon = data,
                    IconWidth = width,
                    IconHeight = height
                }
            ];
        }

        private static List<ModInfo> ReadQuilt(ZipArchive archive, ZipArchiveEntry entry)
        {
            using var stream = entry.Open();
            using var json = JsonDocument.Parse(stream);

            var root = json.RootElement;

            if (!root.TryGetProperty("quilt_loader", out var loader))
                return [];

            if (!loader.TryGetProperty("metadata", out var metadata))
                return [];

            var id = GetJsonString(loader, "id");
            var name = GetJsonString(metadata, "name");
            var version = GetJsonString(loader, "version");

            if (string.IsNullOrWhiteSpace(id))
                return [];

            var iconPath = GetJsonIconPath(metadata, "icon");
            var (data, width, height) = ReadIcon(archive, iconPath);

            return
            [
                new ModInfo
                {
                    Id = id,
                    Name = name ?? id,
                    Version = version ?? string.Empty,
                    Loader = "Quilt",
                    Icon = data,
                    IconWidth = width,
                    IconHeight = height
                }
            ];
        }

        private static List<ModInfo> ReadForge(ZipArchive archive, ZipArchiveEntry entry)
        {
            using var stream = entry.Open();
            using var reader = new StreamReader(stream);

            var model = TomlSerializer.Deserialize<TomlTable>(reader.ReadToEnd());

            if (model == null ||
                !model.TryGetValue("mods", out var mods) ||
                mods is not TomlTableArray modArray)
                return [];

            var results = new List<ModInfo>();

            string loader = entry.FullName.Contains("neoforge", StringComparison.OrdinalIgnoreCase)
                ? "NeoForge"
                : "Forge";

            foreach (var mod in modArray)
            {
                if (mod is not TomlTable modTable)
                    continue;

                if (!modTable.TryGetValue("modId", out var idValue))
                    continue;

                var id = idValue?.ToString();

                if (string.IsNullOrWhiteSpace(id))
                    continue;

                modTable.TryGetValue("displayName", out var nameValue);
                modTable.TryGetValue("version", out var versionValue);
                modTable.TryGetValue("logoFile", out var iconValue);

                var (data, width, height) = ReadIcon(archive, iconValue?.ToString());

                results.Add(new ModInfo
                {
                    Id = id,
                    Name = nameValue?.ToString() ?? id,
                    Version = versionValue?.ToString() ?? string.Empty,
                    Loader = loader,
                    Icon = data,
                    IconWidth = width,
                    IconHeight = height
                });
            }

            return results;
        }

        // CONFIG DISCOVERY

        private static void FindConfigFiles(ModInfo mod, string configDirectory)
        {
            if (!Directory.Exists(configDirectory))
                return;

            string[] files;

            try
            {
                files = Directory.GetFiles(configDirectory, "*", SearchOption.AllDirectories);
            }
            catch
            {
                return;
            }

            foreach (string file in files)
            {
                if (!SupportedConfigExtensions.Contains(Path.GetExtension(file)))
                    continue;

                string fileName = Path.GetFileNameWithoutExtension(file);

                if (!TryMatchConfigName(fileName, mod, out string configType))
                {
                    // Also allow a config named after its mod inside a mod-specific folder.
                    if (!IsInsideModFolder(file, configDirectory, mod))
                        continue;

                    if (!string.Equals(fileName, "config", StringComparison.OrdinalIgnoreCase) &&
                        !string.Equals(fileName, "settings", StringComparison.OrdinalIgnoreCase) &&
                        !string.Equals(fileName, "common", StringComparison.OrdinalIgnoreCase) &&
                        !string.Equals(fileName, "client", StringComparison.OrdinalIgnoreCase) &&
                        !string.Equals(fileName, "server", StringComparison.OrdinalIgnoreCase))
                        continue;

                    configType = ClassifyConfig(fileName, file);
                }

                switch (configType)
                {
                    case "Client":
                        mod.ClientConfigPath ??= file;
                        break;

                    case "Server":
                        mod.ServerConfigPath ??= file;
                        break;

                    default:
                        mod.CommonConfigPath ??= file;
                        break;
                }
            }
        }

        private static bool TryMatchConfigName(string fileName, ModInfo mod, out string configType)
        {
            configType = "Common";

            if (MatchesIdentifier(fileName, mod.Id))
                return true;

            if (MatchesIdentifier(fileName, mod.Name))
                return true;

            foreach (string suffix in ClientSuffixes)
            {
                if (MatchesIdentifierWithSuffix(fileName, mod.Id, suffix) ||
                    MatchesIdentifierWithSuffix(fileName, mod.Name, suffix))
                {
                    configType = "Client";
                    return true;
                }
            }

            foreach (string suffix in ServerSuffixes)
            {
                if (MatchesIdentifierWithSuffix(fileName, mod.Id, suffix) ||
                    MatchesIdentifierWithSuffix(fileName, mod.Name, suffix))
                {
                    configType = "Server";
                    return true;
                }
            }

            return false;
        }

        private static bool MatchesIdentifier(string fileName, string identifier)
        {
            return !string.IsNullOrWhiteSpace(identifier) &&
                   string.Equals(fileName, identifier, StringComparison.OrdinalIgnoreCase);
        }

        private static bool MatchesIdentifierWithSuffix(string fileName, string identifier, string suffix)
        {
            return !string.IsNullOrWhiteSpace(identifier) &&
                   fileName.Length == identifier.Length + suffix.Length &&
                   fileName.StartsWith(identifier, StringComparison.OrdinalIgnoreCase) &&
                   fileName.EndsWith(suffix, StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsInsideModFolder(string file, string configDirectory, ModInfo mod)
        {
            string relativePath = Path.GetRelativePath(configDirectory, file);
            string? directory = Path.GetDirectoryName(relativePath);

            if (string.IsNullOrEmpty(directory))
                return false;

            foreach (string part in directory.Split(
                Path.DirectorySeparatorChar,
                Path.AltDirectorySeparatorChar))
            {
                if (MatchesIdentifier(part, mod.Id) ||
                    MatchesIdentifier(part, mod.Name))
                    return true;
            }

            return false;
        }

        private static string ClassifyConfig(string fileName, string filePath)
        {
            if (string.Equals(fileName, "client", StringComparison.OrdinalIgnoreCase) ||
                filePath.Contains($"{Path.DirectorySeparatorChar}client{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
                return "Client";

            if (string.Equals(fileName, "server", StringComparison.OrdinalIgnoreCase) ||
                filePath.Contains($"{Path.DirectorySeparatorChar}server{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
                return "Server";

            return "Common";
        }

        private static string? GetJsonString(JsonElement element, string property)
        {
            return element.TryGetProperty(property, out var value) &&
                   value.ValueKind == JsonValueKind.String
                ? value.GetString()
                : null;
        }

        private static string? GetJsonIconPath(JsonElement element, string property)
        {
            if (!element.TryGetProperty(property, out var icon))
                return null;

            if (icon.ValueKind == JsonValueKind.String)
                return icon.GetString();

            if (icon.ValueKind == JsonValueKind.Object)
            {
                var icons = new SortedDictionary<int, string>();

                foreach (var item in icon.EnumerateObject())
                {
                    if (int.TryParse(item.Name, out var size) &&
                        item.Value.ValueKind == JsonValueKind.String)
                    {
                        var path = item.Value.GetString();

                        if (!string.IsNullOrWhiteSpace(path))
                            icons[size] = path;
                    }
                }

                if (icons.Count == 0)
                    return null;

                foreach (var item in icons)
                {
                    if (item.Key >= PreferredIconSize)
                        return item.Value;
                }

                return icons.Last().Value;
            }

            return null;
        }

        private static (byte[]? Data, int Width, int Height) ReadIcon(
            ZipArchive archive,
            string? iconPath)
        {
            if (string.IsNullOrWhiteSpace(iconPath))
                return (null, 0, 0);

            iconPath = iconPath.Replace('\\', '/').TrimStart('/');

            var entry = archive.GetEntry(iconPath);

            if (entry == null || entry.Length <= 0 || entry.Length > MaxCompressedIconSize)
                return (null, 0, 0);

            try
            {
                using var stream = entry.Open();
                using var memoryStream = new MemoryStream();

                stream.CopyTo(memoryStream);

                using var image = Stbi.LoadFromMemory(memoryStream.ToArray(), 4);

                int width = image.Width;
                int height = image.Height;

                if (width <= 0 || height <= 0 || width > 4096 || height > 4096)
                    return (null, 0, 0);

                byte[] pixels = image.Data.ToArray();

                if (width <= MaxIconDimension && height <= MaxIconDimension)
                    return (pixels, width, height);

                float scale = Math.Min(
                    (float)MaxIconDimension / width,
                    (float)MaxIconDimension / height
                );

                int newWidth = Math.Max(1, (int)Math.Round(width * scale));
                int newHeight = Math.Max(1, (int)Math.Round(height * scale));

                byte[] resized = ResizeRgba(
                    pixels,
                    width,
                    height,
                    newWidth,
                    newHeight
                );

                return (resized, newWidth, newHeight);
            }
            catch
            {
                return (null, 0, 0);
            }
        }

        private static byte[] ResizeRgba(
            byte[] source,
            int sourceWidth,
            int sourceHeight,
            int targetWidth,
            int targetHeight)
        {
            var result = new byte[targetWidth * targetHeight * 4];

            float xRatio = (float)sourceWidth / targetWidth;
            float yRatio = (float)sourceHeight / targetHeight;

            for (int y = 0; y < targetHeight; y++)
            {
                float sourceY = Math.Clamp(
                    (y + 0.5f) * yRatio - 0.5f,
                    0f,
                    sourceHeight - 1f
                );

                int y0 = (int)MathF.Floor(sourceY);
                int y1 = Math.Min(y0 + 1, sourceHeight - 1);
                float fy = sourceY - y0;

                for (int x = 0; x < targetWidth; x++)
                {
                    float sourceX = Math.Clamp(
                        (x + 0.5f) * xRatio - 0.5f,
                        0f,
                        sourceWidth - 1f
                    );

                    int x0 = (int)MathF.Floor(sourceX);
                    int x1 = Math.Min(x0 + 1, sourceWidth - 1);
                    float fx = sourceX - x0;

                    int p00 = (y0 * sourceWidth + x0) * 4;
                    int p10 = (y0 * sourceWidth + x1) * 4;
                    int p01 = (y1 * sourceWidth + x0) * 4;
                    int p11 = (y1 * sourceWidth + x1) * 4;

                    int output = (y * targetWidth + x) * 4;

                    for (int c = 0; c < 4; c++)
                    {
                        float top = source[p00 + c] * (1f - fx) +
                                    source[p10 + c] * fx;

                        float bottom = source[p01 + c] * (1f - fx) +
                                       source[p11 + c] * fx;

                        result[output + c] = (byte)Math.Clamp(
                            (int)MathF.Round(top * (1f - fy) + bottom * fy),
                            0,
                            255
                        );
                    }
                }
            }

            return result;
        }
    }
}
