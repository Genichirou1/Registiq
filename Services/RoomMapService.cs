using Registiq.Entities;
using System.IO;
using System.Text.Json;
using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;

namespace Registiq.Services
{
    public static class RoomMapService
    {
        private static readonly string FilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Registiq", "room_map.json");

        public static async Task<RoomLayout> LoadAsync()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
                if (!File.Exists(FilePath))
                    return new RoomLayout();

                var json = await File.ReadAllTextAsync(FilePath);
                return JsonSerializer.Deserialize<RoomLayout>(json) ?? new RoomLayout();
            }
            catch
            {
                return new RoomLayout();
            }
        }

        public static async Task SaveAsync(RoomLayout layout)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            var options = new JsonSerializerOptions { WriteIndented = true };
            var json = JsonSerializer.Serialize(layout, options);
            await File.WriteAllTextAsync(FilePath, json);
        }
    }
}