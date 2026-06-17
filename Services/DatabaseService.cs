using System;
using System.Collections.Generic;
using System.Data.SQLite;
using GameModManager.Models;

namespace GameModManager.Services
{
    public class DatabaseService
    {
        private readonly string _connectionString;

        public DatabaseService(string connectionString)
        {
            _connectionString = connectionString;
        }

        public void InitializeDatabase()
        {
            using var conn = new SQLiteConnection(_connectionString);
            conn.Open();

            string createMods = @"CREATE TABLE IF NOT EXISTS Mods (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL,
                Description TEXT,
                Category TEXT,
                Tags TEXT,
                Version TEXT,
                FilePath TEXT NOT NULL,
                IsActive INTEGER DEFAULT 0,
                FileHash TEXT,
                FileSize INTEGER DEFAULT 0,
                AddedDate TEXT DEFAULT (datetime('now'))
            )";
            using var cmd1 = new SQLiteCommand(createMods, conn);
            cmd1.ExecuteNonQuery();

            string createProfiles = @"CREATE TABLE IF NOT EXISTS Profiles (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL,
                Description TEXT,
                CreatedDate TEXT DEFAULT (datetime('now'))
            )";
            using var cmd2 = new SQLiteCommand(createProfiles, conn);
            cmd2.ExecuteNonQuery();

            string createProfileMods = @"CREATE TABLE IF NOT EXISTS ProfileMods (
                ModId INTEGER NOT NULL,
                ProfileId INTEGER NOT NULL,
                PRIMARY KEY (ModId, ProfileId),
                FOREIGN KEY (ModId) REFERENCES Mods(Id) ON DELETE CASCADE,
                FOREIGN KEY (ProfileId) REFERENCES Profiles(Id) ON DELETE CASCADE
            )";
            using var cmd3 = new SQLiteCommand(createProfileMods, conn);
            cmd3.ExecuteNonQuery();

            string createLogs = @"CREATE TABLE IF NOT EXISTS OperationLogs (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                CommandName TEXT NOT NULL,
                ModId INTEGER,
                ModName TEXT,
                Timestamp TEXT DEFAULT (datetime('now')),
                Details TEXT
            )";
            using var cmd4 = new SQLiteCommand(createLogs, conn);
            cmd4.ExecuteNonQuery();

            MigrateOldLogEntries(conn);
        }

        private void MigrateOldLogEntries(SQLiteConnection conn)
        {
            var updates = new List<(int id, string action, string modName)>();
            using (var cmd = new SQLiteCommand(@"SELECT Id, CommandName FROM OperationLogs WHERE (ModName IS NULL OR ModName = '') AND CommandName LIKE '%:%'", conn))
            using (var reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    var id = Convert.ToInt32(reader["Id"]);
                    var full = reader["CommandName"].ToString();
                    var colonIdx = full.IndexOf(':');
                    if (colonIdx > 0)
                    {
                        var action = full.Substring(0, colonIdx).Trim();
                        var modName = full.Substring(colonIdx + 1).Trim();
                        var vIdx = modName.LastIndexOf(" v", StringComparison.Ordinal);
                        if (vIdx > 0)
                            modName = modName.Substring(0, vIdx);
                        updates.Add((id, action, modName));
                    }
                }
            }
            foreach (var (id, action, modName) in updates)
            {
                using var upd = new SQLiteCommand("UPDATE OperationLogs SET CommandName = @cmd, ModName = @mod WHERE Id = @id", conn);
                upd.Parameters.AddWithValue("@cmd", action);
                upd.Parameters.AddWithValue("@mod", modName);
                upd.Parameters.AddWithValue("@id", id);
                upd.ExecuteNonQuery();
            }
        }

        public List<Mod> GetAllMods()
        {
            var result = new List<Mod>();
            using var conn = new SQLiteConnection(_connectionString);
            conn.Open();
            using var cmd = new SQLiteCommand("SELECT * FROM Mods ORDER BY Name", conn);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
                result.Add(ReadMod(reader));
            return result;
        }

        public Mod GetMod(int id)
        {
            using var conn = new SQLiteConnection(_connectionString);
            conn.Open();
            using var cmd = new SQLiteCommand("SELECT * FROM Mods WHERE Id = @id", conn);
            cmd.Parameters.AddWithValue("@id", id);
            using var reader = cmd.ExecuteReader();
            if (reader.Read())
                return ReadMod(reader);
            return null;
        }

        public void AddMod(Mod mod)
        {
            using var conn = new SQLiteConnection(_connectionString);
            conn.Open();
            using var cmd = new SQLiteCommand(@"INSERT INTO Mods (Name, Description, Category, Tags, Version, FilePath, IsActive, FileHash, FileSize, AddedDate)
                VALUES (@name, @desc, @cat, @tags, @ver, @path, @active, @hash, @size, @date)", conn);
            cmd.Parameters.AddWithValue("@name", mod.Name);
            cmd.Parameters.AddWithValue("@desc", mod.Description ?? "");
            cmd.Parameters.AddWithValue("@cat", mod.Category ?? "");
            cmd.Parameters.AddWithValue("@tags", mod.Tags ?? "");
            cmd.Parameters.AddWithValue("@ver", mod.Version ?? "");
            cmd.Parameters.AddWithValue("@path", mod.FilePath);
            cmd.Parameters.AddWithValue("@active", mod.IsActive ? 1 : 0);
            cmd.Parameters.AddWithValue("@hash", mod.FileHash ?? "");
            cmd.Parameters.AddWithValue("@size", mod.FileSize);
            cmd.Parameters.AddWithValue("@date", mod.AddedDate.ToString("yyyy-MM-dd HH:mm:ss"));
            cmd.ExecuteNonQuery();
            mod.Id = (int)conn.LastInsertRowId;
        }

        public void UpdateMod(Mod mod)
        {
            using var conn = new SQLiteConnection(_connectionString);
            conn.Open();
            using var cmd = new SQLiteCommand(@"UPDATE Mods SET Name=@name, Description=@desc, Category=@cat, Tags=@tags,
                Version=@ver, FilePath=@path, IsActive=@active, FileHash=@hash, FileSize=@size WHERE Id=@id", conn);
            cmd.Parameters.AddWithValue("@id", mod.Id);
            cmd.Parameters.AddWithValue("@name", mod.Name);
            cmd.Parameters.AddWithValue("@desc", mod.Description ?? "");
            cmd.Parameters.AddWithValue("@cat", mod.Category ?? "");
            cmd.Parameters.AddWithValue("@tags", mod.Tags ?? "");
            cmd.Parameters.AddWithValue("@ver", mod.Version ?? "");
            cmd.Parameters.AddWithValue("@path", mod.FilePath);
            cmd.Parameters.AddWithValue("@active", mod.IsActive ? 1 : 0);
            cmd.Parameters.AddWithValue("@hash", mod.FileHash ?? "");
            cmd.Parameters.AddWithValue("@size", mod.FileSize);
            cmd.ExecuteNonQuery();
        }

        public void DeleteMod(int id)
        {
            using var conn = new SQLiteConnection(_connectionString);
            conn.Open();
            using var cmd = new SQLiteCommand("DELETE FROM Mods WHERE Id = @id", conn);
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
        }

        public List<Mod> SearchMods(string query)
        {
            var result = new List<Mod>();
            using var conn = new SQLiteConnection(_connectionString);
            conn.Open();
            using var cmd = new SQLiteCommand(@"SELECT * FROM Mods WHERE
                Name LIKE @q OR Description LIKE @q OR Category LIKE @q OR Tags LIKE @q ORDER BY Name", conn);
            cmd.Parameters.AddWithValue("@q", $"%{query}%");
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
                result.Add(ReadMod(reader));
            return result;
        }

        public List<Mod> FilterByCategory(string category)
        {
            var result = new List<Mod>();
            using var conn = new SQLiteConnection(_connectionString);
            conn.Open();
            using var cmd = new SQLiteCommand("SELECT * FROM Mods WHERE Category = @cat ORDER BY Name", conn);
            cmd.Parameters.AddWithValue("@cat", category);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
                result.Add(ReadMod(reader));
            return result;
        }

        public Mod GetModByHash(string hash)
        {
            using var conn = new SQLiteConnection(_connectionString);
            conn.Open();
            using var cmd = new SQLiteCommand("SELECT * FROM Mods WHERE FileHash = @hash LIMIT 1", conn);
            cmd.Parameters.AddWithValue("@hash", hash);
            using var reader = cmd.ExecuteReader();
            if (reader.Read())
                return ReadMod(reader);
            return null;
        }

        public List<Mod> FilterByTag(string tag)
        {
            var result = new List<Mod>();
            using var conn = new SQLiteConnection(_connectionString);
            conn.Open();
            using var cmd = new SQLiteCommand("SELECT * FROM Mods WHERE Tags LIKE @tag ORDER BY Name", conn);
            cmd.Parameters.AddWithValue("@tag", $"%{tag}%");
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
                result.Add(ReadMod(reader));
            return result;
        }

        public List<Mod> FilterByVersion(string version)
        {
            var result = new List<Mod>();
            using var conn = new SQLiteConnection(_connectionString);
            conn.Open();
            using var cmd = new SQLiteCommand("SELECT * FROM Mods WHERE Version LIKE @ver ORDER BY Name", conn);
            cmd.Parameters.AddWithValue("@ver", $"%{version}%");
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
                result.Add(ReadMod(reader));
            return result;
        }

        public List<Mod> FilterByAll(string category, string tag, string version)
        {
            var result = new List<Mod>();
            using var conn = new SQLiteConnection(_connectionString);
            conn.Open();
            var sql = "SELECT * FROM Mods WHERE 1=1";
            if (!string.IsNullOrEmpty(category))
                sql += " AND Category = @cat";
            if (!string.IsNullOrEmpty(tag))
                sql += " AND Tags LIKE @tag";
            if (!string.IsNullOrEmpty(version))
                sql += " AND Version LIKE @ver";
            sql += " ORDER BY Name";
            using var cmd = new SQLiteCommand(sql, conn);
            if (!string.IsNullOrEmpty(category))
                cmd.Parameters.AddWithValue("@cat", category);
            if (!string.IsNullOrEmpty(tag))
                cmd.Parameters.AddWithValue("@tag", $"%{tag}%");
            if (!string.IsNullOrEmpty(version))
                cmd.Parameters.AddWithValue("@ver", $"%{version}%");
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
                result.Add(ReadMod(reader));
            return result;
        }

        public List<string> GetAllCategories()
        {
            var result = new List<string>();
            using var conn = new SQLiteConnection(_connectionString);
            conn.Open();
            using var cmd = new SQLiteCommand("SELECT DISTINCT Category FROM Mods WHERE Category IS NOT NULL AND Category != '' ORDER BY Category", conn);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
                result.Add(reader["Category"].ToString());
            return result;
        }

        public List<Profile> GetAllProfiles()
        {
            var result = new List<Profile>();
            using var conn = new SQLiteConnection(_connectionString);
            conn.Open();
            using var cmd = new SQLiteCommand("SELECT * FROM Profiles ORDER BY Name", conn);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                result.Add(new Profile
                {
                    Id = Convert.ToInt32(reader["Id"]),
                    Name = reader["Name"].ToString(),
                    Description = reader["Description"]?.ToString(),
                    CreatedDate = DateTime.Parse(reader["CreatedDate"].ToString())
                });
            }
            return result;
        }

        public Profile GetProfile(int id)
        {
            using var conn = new SQLiteConnection(_connectionString);
            conn.Open();
            using var cmd = new SQLiteCommand("SELECT * FROM Profiles WHERE Id = @id", conn);
            cmd.Parameters.AddWithValue("@id", id);
            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                return new Profile
                {
                    Id = Convert.ToInt32(reader["Id"]),
                    Name = reader["Name"].ToString(),
                    Description = reader["Description"]?.ToString(),
                    CreatedDate = DateTime.Parse(reader["CreatedDate"].ToString())
                };
            }
            return null;
        }

        public void AddProfile(Profile profile)
        {
            using var conn = new SQLiteConnection(_connectionString);
            conn.Open();
            using var cmd = new SQLiteCommand(@"INSERT INTO Profiles (Name, Description, CreatedDate)
                VALUES (@name, @desc, @date)", conn);
            cmd.Parameters.AddWithValue("@name", profile.Name);
            cmd.Parameters.AddWithValue("@desc", profile.Description ?? "");
            cmd.Parameters.AddWithValue("@date", profile.CreatedDate.ToString("yyyy-MM-dd HH:mm:ss"));
            cmd.ExecuteNonQuery();
            profile.Id = (int)conn.LastInsertRowId;
        }

        public void DeleteProfile(int id)
        {
            using var conn = new SQLiteConnection(_connectionString);
            conn.Open();
            using var cmd = new SQLiteCommand("DELETE FROM Profiles WHERE Id = @id", conn);
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
        }

        public void AddModToProfile(int modId, int profileId)
        {
            using var conn = new SQLiteConnection(_connectionString);
            conn.Open();
            using var cmd = new SQLiteCommand("INSERT OR IGNORE INTO ProfileMods (ModId, ProfileId) VALUES (@mid, @pid)", conn);
            cmd.Parameters.AddWithValue("@mid", modId);
            cmd.Parameters.AddWithValue("@pid", profileId);
            cmd.ExecuteNonQuery();
        }

        public void RemoveModFromProfile(int modId, int profileId)
        {
            using var conn = new SQLiteConnection(_connectionString);
            conn.Open();
            using var cmd = new SQLiteCommand("DELETE FROM ProfileMods WHERE ModId = @mid AND ProfileId = @pid", conn);
            cmd.Parameters.AddWithValue("@mid", modId);
            cmd.Parameters.AddWithValue("@pid", profileId);
            cmd.ExecuteNonQuery();
        }

        public HashSet<int> GetAllProfileModIds()
        {
            var result = new HashSet<int>();
            using var conn = new SQLiteConnection(_connectionString);
            conn.Open();
            using var cmd = new SQLiteCommand("SELECT DISTINCT ModId FROM ProfileMods", conn);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
                result.Add(Convert.ToInt32(reader["ModId"]));
            return result;
        }

        public List<Mod> GetModsForProfile(int profileId)
        {
            var result = new List<Mod>();
            using var conn = new SQLiteConnection(_connectionString);
            conn.Open();
            using var cmd = new SQLiteCommand(@"SELECT m.* FROM Mods m
                INNER JOIN ProfileMods pm ON m.Id = pm.ModId
                WHERE pm.ProfileId = @pid ORDER BY m.Name", conn);
            cmd.Parameters.AddWithValue("@pid", profileId);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
                result.Add(ReadMod(reader));
            return result;
        }

        public void AddOperationLog(OperationLog log)
        {
            using var conn = new SQLiteConnection(_connectionString);
            conn.Open();
            using var cmd = new SQLiteCommand(@"INSERT INTO OperationLogs (CommandName, ModId, ModName, Timestamp, Details)
                VALUES (@cmd, @mid, @mname, @ts, @details)", conn);
            cmd.Parameters.AddWithValue("@cmd", log.CommandName);
            cmd.Parameters.AddWithValue("@mid", (object)log.ModId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@mname", log.ModName ?? "");
            cmd.Parameters.AddWithValue("@ts", log.Timestamp.ToString("yyyy-MM-dd HH:mm:ss"));
            cmd.Parameters.AddWithValue("@details", log.Details ?? "");
            cmd.ExecuteNonQuery();
        }

        public List<OperationLog> GetAllOperationLogs()
        {
            var result = new List<OperationLog>();
            using var conn = new SQLiteConnection(_connectionString);
            conn.Open();
            using var cmd = new SQLiteCommand("SELECT * FROM OperationLogs ORDER BY Timestamp DESC", conn);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                result.Add(new OperationLog
                {
                    Id = Convert.ToInt32(reader["Id"]),
                    CommandName = reader["CommandName"].ToString(),
                    ModId = reader["ModId"] != DBNull.Value ? Convert.ToInt32(reader["ModId"]) : null,
                    ModName = reader["ModName"]?.ToString(),
                    Timestamp = DateTime.Parse(reader["Timestamp"].ToString()),
                    Details = reader["Details"]?.ToString()
                });
            }
            return result;
        }

        private static Mod ReadMod(SQLiteDataReader reader)
        {
            return new Mod
            {
                Id = Convert.ToInt32(reader["Id"]),
                Name = reader["Name"].ToString(),
                Description = reader["Description"]?.ToString(),
                Category = reader["Category"]?.ToString(),
                Tags = reader["Tags"]?.ToString(),
                Version = reader["Version"]?.ToString(),
                FilePath = reader["FilePath"].ToString(),
                IsActive = Convert.ToInt32(reader["IsActive"]) == 1,
                FileHash = reader["FileHash"]?.ToString(),
                FileSize = Convert.ToInt64(reader["FileSize"]),
                AddedDate = DateTime.Parse(reader["AddedDate"].ToString())
            };
        }
    }
}
