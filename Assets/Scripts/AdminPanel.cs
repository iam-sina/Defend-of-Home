using System.IO;
using System.Text;
using TMPro;
using UnityEngine;

public class AdminPanel : MonoBehaviour
{
    [SerializeField] TMP_Text listText;
    [SerializeField] TMP_Text statusText;
    [SerializeField] TMP_InputField targetInput;     // username or match ID
    [SerializeField] TMP_InputField passwordInput;   // new password (for Reset Password)

    enum View { Users, Matches, Log }
    View view = View.Users;

    int AdminId()
    {
        if (!PlayerSession.IsLoggedIn) return -1;
        UserInfo u = Database.GetUser(PlayerSession.Username);
        return u != null ? u.id : -1;
    }

    void OnEnable()
    {
        listText.richText = false;   // so odd usernames can't break the layout
        targetInput.text = "";
        passwordInput.text = "";
        statusText.text = "";
        view = View.Users;
        Refresh();
    }

    // ---------- Views ----------
    public void ShowUsers()   { view = View.Users;   Refresh(); }
    public void ShowMatches() { view = View.Matches; Refresh(); }
    public void ShowLog()     { view = View.Log;     Refresh(); }

    static string Fmt(string seconds)
    {
        int s;
        int.TryParse(seconds, out s);
        return string.Format("{0:00}:{1:00}", s / 60, s % 60);
    }

    void Refresh()
    {
        int me = AdminId();
        StringBuilder sb = new StringBuilder();

        if (view == View.Users)
        {
            sb.AppendLine("USERS\n");
            var rows = Database.GetUserList(me);
            foreach (string[] r in rows)
                sb.AppendLine("#" + r[0] + "   " + r[1] + "   [" + r[2] + "]   matches: " + r[3] +
                              "   last login: " + (r[4] == "" ? "never" : r[4]));
            if (rows.Count == 0) sb.AppendLine("(nothing to show)");
        }
        else if (view == View.Matches)
        {
            sb.AppendLine("MATCHES (newest first)\n");
            var rows = Database.GetAllMatches(me, 30);
            foreach (string[] r in rows)
                sb.AppendLine("Match " + r[0] + "   " + r[1] + "   " + Fmt(r[2]) + "   " +
                              r[3] + " (" + r[4] + ") vs " + r[5] + " (" + r[6] + ")   winner: " + r[7]);
            if (rows.Count == 0) sb.AppendLine("(nothing to show)");
        }
        else
        {
            sb.AppendLine("ADMIN LOG (newest first)\n");
            var rows = Database.GetAdminLog(me, 30);
            foreach (string[] r in rows)
                sb.AppendLine(r[0] + "   " + r[1] + "   " + r[2] + "   " + r[3]);
            if (rows.Count == 0) sb.AppendLine("(nothing to show)");
        }

        listText.text = sb.ToString();
    }

    void Report(string error, string success)
    {
        statusText.text = (error == null) ? success : error;
        statusText.color = (error == null) ? Color.green : Color.red;
        Refresh();
    }

    // ---------- Actions (they all use the text in the "target" box) ----------
    public void MakeAdmin()
    {
        string who = targetInput.text.Trim();
        Report(Database.SetRole(AdminId(), who, "Admin"), who + " is now an Admin.");
    }

    public void MakeUser()
    {
        string who = targetInput.text.Trim();
        Report(Database.SetRole(AdminId(), who, "User"), who + " is now a normal User.");
    }

    public void ResetPassword()
    {
        string who = targetInput.text.Trim();
        string error = Database.ResetPassword(AdminId(), who, passwordInput.text);
        if (error == null) passwordInput.text = "";
        Report(error, "Password changed for " + who + ".");
    }

    public void DeleteUser()
    {
        string who = targetInput.text.Trim();
        Report(Database.DeleteUser(AdminId(), who), "User " + who + " deleted.");
    }

    public void DeleteMatch()
    {
        int id;
        if (!int.TryParse(targetInput.text.Trim(), out id))
        {
            Report("Type the match number in the box first.", "");
            return;
        }
        Report(Database.DeleteMatch(AdminId(), id), "Match " + id + " deleted.");
    }

    // ---------- Report export (opens in Excel) ----------
    static string Csv(string v)
    {
        if (v.Contains(",") || v.Contains("\"") || v.Contains("\n"))
            return "\"" + v.Replace("\"", "\"\"") + "\"";
        return v;
    }

    public void ExportMatchesCsv()
    {
        int me = AdminId();
        var rows = Database.GetAllMatches(me, 100000);
        if (rows.Count == 0) { Report("Nothing to export.", ""); return; }

        StringBuilder sb = new StringBuilder();
        sb.Append("match_id,started_at,duration_seconds,player1,player1_score,player2,player2_score,winner\n");
        foreach (string[] r in rows)
        {
            for (int i = 0; i < r.Length; i++)
            {
                sb.Append(Csv(r[i]));
                sb.Append(i < r.Length - 1 ? "," : "\n");
            }
        }

        try
        {
            string path = Path.Combine(Application.persistentDataPath,
                "matches_report_" + System.DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".csv");
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
            Database.LogExport(me, path);
            Report(null, "Saved: " + path);
        }
        catch (System.Exception e)
        {
            Report("Could not save the file: " + e.Message, "");
        }
    }
}