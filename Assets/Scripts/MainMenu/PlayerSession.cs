using System;
using System.Collections.Generic;

/// <summary>Who is playing right now. Static, so it survives scene changes.</summary>
public static class PlayerSession
{
    // Player 1 (the person who went through the main menu)
    public static string Username { get; private set; }
    public static bool IsGuest { get; private set; }
    public static bool IsLoggedIn { get { return !IsGuest && !string.IsNullOrEmpty(Username); } }
    public static bool HasSession { get { return IsGuest || IsLoggedIn; } }
    public static string Player1Display { get { return IsLoggedIn ? Username : "Guest"; } }

    // Player 2 (chosen when a match starts)
    public static string Player2Name { get; private set; }
    public static bool Player2IsGuest { get; private set; }
    public static bool Player2LoggedIn { get { return !Player2IsGuest && !string.IsNullOrEmpty(Player2Name); } }
    public static bool HasPlayer2 { get { return Player2IsGuest || Player2LoggedIn; } }
    public static string Player2Display { get { return Player2LoggedIn ? Player2Name : "Guest"; } }

    public static void LoginAs(string name) { Username = name; IsGuest = false; }
    public static void PlayAsGuest() { Username = null; IsGuest = true; }

    public static void SetPlayer2Account(string name) { Player2Name = name; Player2IsGuest = false; }
    public static void SetPlayer2Guest() { Player2Name = null; Player2IsGuest = true; }
    public static void ClearPlayer2() { Player2Name = null; Player2IsGuest = false; }

    public static void Clear() { Username = null; IsGuest = false; ClearPlayer2(); }
}

// Simple row used by the menu's history and leaderboard lists
[Serializable]
public class MatchEntry
{
    public string player;
    public string opponent;
    public int score;
    public int opponentScore;
    public string result;   // "Win" or "Loss"
    public string date;
}

/// <summary>Bridge between the menu and the SQLite database.</summary>
public static class SaveSystem
{
    /// <summary>Returns an error message, or null on success.</summary>
    public static string SignUp(string name, string password)
    {
        UserInfo user;
        return Database.SignUp(name, password, out user);
    }

    /// <summary>Returns an error message, or null on success. accountName gets the stored username.</summary>
    public static string Authenticate(string name, string password, out string accountName)
    {
        accountName = null;
        UserInfo user;
        string error = Database.Login(name, password, out user);
        if (error != null) return error;
        accountName = user.username;
        return null;
    }

    // The database rows of the two players (used by GameManager when saving a match)
    public static UserInfo GetPlayer1User()
    {
        if (PlayerSession.IsLoggedIn)
        {
            UserInfo u = Database.GetUser(PlayerSession.Username);
            if (u != null) return u;
        }
        return Database.GetGuest(1);
    }

    public static UserInfo GetPlayer2User()
    {
        if (PlayerSession.Player2LoggedIn)
        {
            UserInfo u = Database.GetUser(PlayerSession.Player2Name);
            if (u != null) return u;
        }
        return Database.GetGuest(2);
    }

    /// <summary>Newest first.</summary>
    public static List<MatchEntry> GetHistory(string player)
    {
        List<MatchEntry> list = new List<MatchEntry>();
        UserInfo u = Database.GetUser(player);
        if (u == null) return list;

        foreach (string[] r in Database.GetMatchHistory(u.id, 30))
        {
            list.Add(new MatchEntry
            {
                player = player,
                date = r[0],
                opponent = r[2],
                score = int.Parse(r[3]),
                opponentScore = int.Parse(r[4]),
                result = (r[7] == "WIN") ? "Win" : "Loss"
            });
        }
        return list;
    }

    /// <summary>Total score per registered player, highest first.</summary>
    public static List<MatchEntry> GetLeaderboard(int top = 10)
    {
        List<MatchEntry> list = new List<MatchEntry>();
        foreach (string[] r in Database.GetLeaderboard(top))
        {
            list.Add(new MatchEntry { player = r[0], score = int.Parse(r[3]) });
        }
        return list;
    }
    public static bool IsPlayer1Admin()
    {
        if (!PlayerSession.IsLoggedIn) return false;
        UserInfo u = Database.GetUser(PlayerSession.Username);
        return u != null && u.role == "Admin";
    }
}