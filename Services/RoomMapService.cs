using Registiq.Entities;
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
                    return CreateDefaultLayout();

                var json = await File.ReadAllTextAsync(FilePath);
                var layout = JsonSerializer.Deserialize<RoomLayout>(json) ?? new RoomLayout();

                // Migrate legacy format: Rooms list without Floors
                if (layout.Floors.Count == 0)
                {
                    var floor = new FloorData { Name = "Этаж 1", Order = 0 };
                    if (layout.Rooms?.Count > 0)
                        floor.Rooms = layout.Rooms;
                    layout.Floors.Add(floor);
                    layout.Rooms = null;
                }

                return layout;
            }
            catch
            {
                return CreateDefaultLayout();
            }
        }

        public static async Task SaveAsync(RoomLayout layout)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            layout.Rooms = null; // don't persist legacy field
            var options = new JsonSerializerOptions { WriteIndented = true };
            var json = JsonSerializer.Serialize(layout, options);
            await File.WriteAllTextAsync(FilePath, json);
        }

        private static RoomLayout CreateDefaultLayout()
        {
            var layout = new RoomLayout();
            layout.Floors.Add(new FloorData { Name = "Этаж 1", Order = 0 });
            return layout;
        }
    }
}