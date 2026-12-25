using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using Mono.Data.Sqlite;
using UnityEngine;

public class UserInfo
{
    public int id;
    public string username;
    public string role;   // "Admin", "User" or "Guest"
    public bool IsGuest { get { return role == "Guest"; } }
}

public static class Database
{
    private static string dbPath;
    private static bool initialized = false;
    private const int Iterations = 10000;

    // ---------- Setup ----------

        private static readonly Dictionary<string, string[]> RequiredColumns = new Dictionary<string, string[]>
    {
        { "Roles",        new[] { "role_id", "role_name", "description" } },
        { "Users",        new[] { "user_id", "username", "password_hash", "password_salt", "role_id", "is_active", "created_at", "last_login_at" } },
        { "Matches",      new[] { "match_id", "started_at", "ended_at", "duration_seconds", "winner_user_id", "end_reason", "game_version" } },
        { "MatchPlayers", new[] { "match_player_id", "match_id", "user_id", "player_slot", "player_name", "score", "hits", "kills", "deaths", "home_hits", "is_winner" } },
        { "AdminLog",     new[] { "log_id", "admin_user_id", "attempted_username", "action", "target_type", "target_id", "details", "machine_name", "logged_at" } }
    };

    // Returns null if the file is fine, otherwise a description of the problem
    private static string CheckSchema(string path)
    {
        if (!File.Exists(path)) return "file does not exist";
        try
        {
            using (SqliteConnection c = new SqliteConnection("URI=file:" + path))
            {
                c.Open();
                foreach (KeyValuePair<string, string[]> table in RequiredColumns)
                {
                    HashSet<string> found = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    using (SqliteCommand cmd = c.CreateCommand())
                    {
                        cmd.CommandText = "PRAGMA table_info(" + table.Key + ");";
                        using (SqliteDataReader rd = cmd.ExecuteReader())
                        {
                            while (rd.Read()) found.Add(rd.GetString(1));
                        }
                    }
                    if (found.Count == 0) return "table '" + table.Key + "' is missing";
                    foreach (string col in table.Value)
                        if (!found.Contains(col)) return "table '" + table.Key + "' has no column '" + col + "'";
                }
            }
        }
        catch (Exception e)
        {
            return e.Message;
        }
        return null;
    }

    public static void Init()
    {
        if (initialized) return;

        string livePath = Path.Combine(Application.persistentDataPath, "game.db");
        string template = Path.Combine(Application.streamingAssetsPath, "game.db");

        string problem = CheckSchema(livePath);
        if (problem != null)
        {
            Debug.Log("Live database not usable (" + problem + "). Copying the template.");

            if (!File.Exists(template))
            {
                Debug.LogError("Template not found: " + template);
                return;
            }

            File.Copy(template, livePath, true);

            problem = CheckSchema(livePath);
            if (problem != null)
            {
                Debug.LogError("The TEMPLATE game.db is wrong: " + problem + ". Fix it in DB Browser: " + template);
                return;
            }
        }

        dbPath = livePath;
        initialized = true;
        Debug.Log("Using database: " + dbPath);
        EnsureViews();
        EnsureAdmin();
    }

    private static SqliteConnection Open()
    {
        if (!initialized) throw new Exception("Database is not initialized. See the earlier error in the Console.");

        SqliteConnection c = new SqliteConnection("URI=file:" + dbPath);
        c.Open();
        using (SqliteCommand cmd = c.CreateCommand())
        {
            cmd.CommandText = "PRAGMA foreign_keys = ON;";
            cmd.ExecuteNonQuery();
        }
        return c;
    }

    // Creates a first admin account (admin / admin123) if none exists
    private static void EnsureAdmin()
    {
        using (SqliteConnection c = Open())
        using (SqliteCommand cmd = c.CreateCommand())
        {
            cmd.CommandText = "SELECT COUNT(*) FROM Users u JOIN Roles r ON r.role_id = u.role_id WHERE r.role_name = 'Admin';";
            long count = (long)cmd.ExecuteScalar();
            if (count == 0)
            {
                CreateUser(c, "admin", "admin123", "Admin");
                Debug.Log("First admin created: admin / admin123 (change this later!)");
            }
        }
    }

    // ---------- Passwords ----------

    private static string Hash(string password, byte[] salt)
    {
        using (Rfc2898DeriveBytes pbkdf2 = new Rfc2898DeriveBytes(password, salt, Iterations))
        {
            return Convert.ToBase64String(pbkdf2.GetBytes(32));
        }
    }

    private static long CreateUser(SqliteConnection c, string username, string password, string roleName)
    {
        string hash = null, saltText = null;
        if (password != null)
        {
            byte[] salt = new byte[16];
            using (RNGCryptoServiceProvider rng = new RNGCryptoServiceProvider()) rng.GetBytes(salt);
            saltText = Convert.ToBase64String(salt);
            hash = Hash(password, salt);
        }

        using (SqliteCommand cmd = c.CreateCommand())
        {
            cmd.CommandText = "INSERT INTO Users (username, password_hash, password_salt, role_id) " +
                              "VALUES (@u, @h, @s, (SELECT role_id FROM Roles WHERE role_name = @r));";
            cmd.Parameters.AddWithValue("@u", username);
            cmd.Parameters.AddWithValue("@h", (object)hash ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@s", (object)saltText ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@r", roleName);
            cmd.ExecuteNonQuery();
        }
        using (SqliteCommand cmd = c.CreateCommand())
        {
            cmd.CommandText = "SELECT last_insert_rowid();";
            return (long)cmd.ExecuteScalar();
        }
    }

    // ---------- Sign up / Login / Guest ----------
    // Login and SignUp return null on success, or an error message to show on screen.

    public static string SignUp(string username, string password, out UserInfo user)
    {
        user = null;
        Init();
        username = (username ?? "").Trim();
        password = password ?? "";

        if (username.Length < 3) return "Username must be at least 3 characters.";
        if (password.Length < 4) return "Password must be at least 4 characters.";
        if (username.ToLower().StartsWith("guest")) return "That name is reserved.";

        using (SqliteConnection c = Open())
        {
            using (SqliteCommand cmd = c.CreateCommand())
            {
                cmd.CommandText = "SELECT COUNT(*) FROM Users WHERE username = @u;";
                cmd.Parameters.AddWithValue("@u", username);
                if ((long)cmd.ExecuteScalar() > 0) return "This username is already taken.";
            }

            long id = CreateUser(c, username, password, "User");
            user = new UserInfo { id = (int)id, username = username, role = "User" };
            return null;
        }
    }

    public static string Login(string username, string password, out UserInfo user)
    {
        user = null;
        Init();
        username = (username ?? "").Trim();
        password = password ?? "";

        using (SqliteConnection c = Open())
        {
            bool found = false;
            int id = 0, active = 0;
            string realName = null, hash = null, saltText = null, role = null;

            using (SqliteCommand cmd = c.CreateCommand())
            {
                cmd.CommandText = "SELECT u.user_id, u.username, u.password_hash, u.password_salt, u.is_active, r.role_name " +
                                  "FROM Users u JOIN Roles r ON r.role_id = u.role_id WHERE u.username = @u;";
                cmd.Parameters.AddWithValue("@u", username);
                using (SqliteDataReader rd = cmd.ExecuteReader())
                {
                    if (rd.Read())
                    {
                        found = true;
                        id = rd.GetInt32(0);
                        realName = rd.GetString(1);
                        if (!rd.IsDBNull(2)) hash = rd.GetString(2);
                        if (!rd.IsDBNull(3)) saltText = rd.GetString(3);
                        active = rd.GetInt32(4);
                        role = rd.GetString(5);
                    }
                }
            }

            bool ok = found && hash != null && saltText != null &&
                      Hash(password, Convert.FromBase64String(saltText)) == hash;

            if (!ok)
            {
                LogAdmin(c, null, username, "LoginFailed", "Wrong username or password");
                return "Wrong username or password.";
            }
            if (active == 0) return "This account is disabled.";

            using (SqliteCommand cmd = c.CreateCommand())
            {
                cmd.CommandText = "UPDATE Users SET last_login_at = datetime('now') WHERE user_id = @id;";
                cmd.Parameters.AddWithValue("@id", id);
                cmd.ExecuteNonQuery();
            }

            if (role == "Admin") LogAdmin(c, id, realName, "Login", null);

            user = new UserInfo { id = id, username = realName, role = role };
            return null;
        }
    }

    public static UserInfo GetUser(string username)
    {
        Init();
        using (SqliteConnection c = Open())
        using (SqliteCommand cmd = c.CreateCommand())
        {
            cmd.CommandText = "SELECT u.user_id, u.username, r.role_name FROM Users u " +
                              "JOIN Roles r ON r.role_id = u.role_id WHERE u.username = @u;";
            cmd.Parameters.AddWithValue("@u", username);
            using (SqliteDataReader rd = cmd.ExecuteReader())
            {
                if (rd.Read())
                    return new UserInfo { id = rd.GetInt32(0), username = rd.GetString(1), role = rd.GetString(2) };
            }
        }
        return null;
    }

    // Guest rows are "Guest 1" and "Guest 2" (one per player slot)
    public static UserInfo GetGuest(int slot)
    {
        Init();
        string name = "Guest " + slot;

        using (SqliteConnection c = Open())
        {
            using (SqliteCommand cmd = c.CreateCommand())
            {
                cmd.CommandText = "SELECT user_id FROM Users WHERE username = @u;";
                cmd.Parameters.AddWithValue("@u", name);
                object result = cmd.ExecuteScalar();
                if (result != null)
                    return new UserInfo { id = Convert.ToInt32(result), username = name, role = "Guest" };
            }

            long id = CreateUser(c, name, null, "Guest");
            return new UserInfo { id = (int)id, username = name, role = "Guest" };
        }
    }

    private static void LogAdmin(SqliteConnection c, int? adminId, string attemptedName, string action, string details)
    {
        using (SqliteCommand cmd = c.CreateCommand())
        {
            cmd.CommandText = "INSERT INTO AdminLog (admin_user_id, attempted_username, action, details, machine_name) " +
                              "VALUES (@a, @n, @act, @d, @m);";
            cmd.Parameters.AddWithValue("@a", adminId.HasValue ? (object)adminId.Value : DBNull.Value);
            cmd.Parameters.AddWithValue("@n", (object)attemptedName ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@act", action);
            cmd.Parameters.AddWithValue("@d", (object)details ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@m", Environment.MachineName);
            cmd.ExecuteNonQuery();
        }
    }

    // ---------- Saving a match ----------

    public static bool SaveMatch(DateTime started, DateTime ended, int durationSeconds, int winnerSlot,
                                 UserInfo u1, PlayerStats s1, UserInfo u2, PlayerStats s2)
    {
        Init();
        try
        {
            using (SqliteConnection c = Open())
            using (SqliteTransaction tx = c.BeginTransaction())
            {
                int winnerId = (winnerSlot == 1) ? u1.id : u2.id;

                long matchId;
                using (SqliteCommand cmd = c.CreateCommand())
                {
                    cmd.Transaction = tx;
                    cmd.CommandText = "INSERT INTO Matches (started_at, ended_at, duration_seconds, winner_user_id, end_reason, game_version) " +
                                      "VALUES (@s, @e, @d, @w, 'HomeDestroyed', @v);";
                    cmd.Parameters.AddWithValue("@s", started.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
                    cmd.Parameters.AddWithValue("@e", ended.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
                    cmd.Parameters.AddWithValue("@d", durationSeconds);
                    cmd.Parameters.AddWithValue("@w", winnerId);
                    cmd.Parameters.AddWithValue("@v", Application.version);
                    cmd.ExecuteNonQuery();
                }
                using (SqliteCommand cmd = c.CreateCommand())
                {
                    cmd.Transaction = tx;
                    cmd.CommandText = "SELECT last_insert_rowid();";
                    matchId = (long)cmd.ExecuteScalar();
                }

                InsertMatchPlayer(c, tx, matchId, u1, 1, s1, winnerSlot == 1);
                InsertMatchPlayer(c, tx, matchId, u2, 2, s2, winnerSlot == 2);

                tx.Commit();
            }
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError("SaveMatch failed: " + e.Message);
            return false;
        }
    }

    private static void InsertMatchPlayer(SqliteConnection c, SqliteTransaction tx, long matchId,
                                          UserInfo u, int slot, PlayerStats s, bool isWinner)
    {
        using (SqliteCommand cmd = c.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = "INSERT INTO MatchPlayers (match_id, user_id, player_slot, player_name, score, hits, kills, deaths, home_hits, is_winner) " +
                              "VALUES (@m, @u, @slot, @n, @sc, @h, @k, @d, @hh, @w);";
            cmd.Parameters.AddWithValue("@m", matchId);
            cmd.Parameters.AddWithValue("@u", u.id);
            cmd.Parameters.AddWithValue("@slot", slot);
            cmd.Parameters.AddWithValue("@n", u.username);
            cmd.Parameters.AddWithValue("@sc", s.score);
            cmd.Parameters.AddWithValue("@h", s.hits);
            cmd.Parameters.AddWithValue("@k", s.kills);
            cmd.Parameters.AddWithValue("@d", s.deaths);
            cmd.Parameters.AddWithValue("@hh", s.homeHits);
            cmd.Parameters.AddWithValue("@w", isWinner ? 1 : 0);
            cmd.ExecuteNonQuery();
        }
    }

    // ---------- Reports ----------

    // columns: username, matches, wins, score, kills, deaths, kd
    public static List<string[]> GetLeaderboard(int limit = 20)
    {
        Init();
        List<string[]> rows = new List<string[]>();
        using (SqliteConnection c = Open())
        using (SqliteCommand cmd = c.CreateCommand())
        {
            cmd.CommandText = "SELECT username, matches_played, wins, total_score, total_kills, total_deaths, kd_ratio " +
                              "FROM v_Leaderboard WHERE role_name <> 'Guest' ORDER BY total_score DESC LIMIT @l;";
            cmd.Parameters.AddWithValue("@l", limit);
            using (SqliteDataReader rd = cmd.ExecuteReader())
            {
                while (rd.Read())
                {
                    rows.Add(new string[] {
                        rd.GetString(0), rd.GetValue(1).ToString(), rd.GetValue(2).ToString(),
                        rd.GetValue(3).ToString(), rd.GetValue(4).ToString(), rd.GetValue(5).ToString(),
                        Convert.ToDouble(rd.GetValue(6)).ToString("0.00", CultureInfo.InvariantCulture)
                    });
                }
            }
        }
        return rows;
    }

    // columns: date, duration, opponent, my score, opponent score, kills, deaths, result
    public static List<string[]> GetMatchHistory(int userId, int limit = 30)
    {
        Init();
        List<string[]> rows = new List<string[]>();
        using (SqliteConnection c = Open())
        using (SqliteCommand cmd = c.CreateCommand())
        {
            cmd.CommandText =
                "SELECT m.started_at, m.duration_seconds, opp.player_name, mp.score, opp.score, mp.kills, mp.deaths, mp.is_winner " +
                "FROM MatchPlayers mp " +
                "JOIN Matches m ON m.match_id = mp.match_id " +
                "JOIN MatchPlayers opp ON opp.match_id = mp.match_id AND opp.user_id <> mp.user_id " +
                "WHERE mp.user_id = @id ORDER BY m.started_at DESC LIMIT @l;";
            cmd.Parameters.AddWithValue("@id", userId);
            cmd.Parameters.AddWithValue("@l", limit);
            using (SqliteDataReader rd = cmd.ExecuteReader())
            {
                while (rd.Read())
                {
                    int secs = Convert.ToInt32(rd.GetValue(1));
                    rows.Add(new string[] {
                        rd.GetString(0),
                        string.Format("{0:00}:{1:00}", secs / 60, secs % 60),
                        rd.GetString(2),
                        rd.GetValue(3).ToString(), rd.GetValue(4).ToString(),
                        rd.GetValue(5).ToString(), rd.GetValue(6).ToString(),
                        Convert.ToInt32(rd.GetValue(7)) == 1 ? "WIN" : "LOSS"
                    });
                }
            }
        }
        return rows;
    }
    
    private static void EnsureViews()
{
    string[] statements = new string[]
    {
        @"CREATE VIEW IF NOT EXISTS v_Leaderboard AS
          SELECT  u.user_id,
                  u.username,
                  r.role_name,
                  COUNT(mp.match_id) AS matches_played,
                  SUM(mp.is_winner)  AS wins,
                  SUM(mp.score)      AS total_score,
                  SUM(mp.kills)      AS total_kills,
                  SUM(mp.deaths)     AS total_deaths,
                  ROUND(1.0 * SUM(mp.kills) / MAX(SUM(mp.deaths), 1), 2) AS kd_ratio
          FROM    Users u
          JOIN    Roles r         ON r.role_id = u.role_id
          JOIN    MatchPlayers mp ON mp.user_id = u.user_id
          GROUP BY u.user_id;",

        @"CREATE VIEW IF NOT EXISTS v_MatchHistory AS
          SELECT  mp.user_id,
                  m.match_id,
                  m.started_at,
                  m.duration_seconds,
                  mp.player_name,
                  opp.player_name AS opponent_name,
                  mp.score,
                  opp.score       AS opponent_score,
                  mp.kills,
                  mp.deaths,
                  mp.is_winner
          FROM    MatchPlayers mp
          JOIN    Matches m         ON m.match_id = mp.match_id
          JOIN    MatchPlayers opp  ON opp.match_id = mp.match_id AND opp.player_slot <> mp.player_slot;"
    };

    using (SqliteConnection c = Open())
    {
        foreach (string sql in statements)
        {
            using (SqliteCommand cmd = c.CreateCommand())
            {
                cmd.CommandText = sql;
                cmd.ExecuteNonQuery();
            }
        }
    }
}
}