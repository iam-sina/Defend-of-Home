public static class GameData
{
    public static string player1Name = "Player 1";
    public static string player2Name = "Player 2";

    public static UserInfo player1User;   // set after player 1 logs in / signs up / plays as guest
    public static UserInfo player2User;

    // The slot that still needs to be filled: 1 first, then 2
    public static int NextSlot { get { return player1User == null ? 1 : 2; } }

    public static void SetPlayer(int slot, UserInfo user)
    {
        if (slot == 1) { player1User = user; player1Name = user.username; }
        else           { player2User = user; player2Name = user.username; }
    }

    // Call this when returning to the very first login screen
    public static void ResetPlayers()
    {
        player1User = null;
        player2User = null;
        player1Name = "Player 1";
        player2Name = "Player 2";
    }
}