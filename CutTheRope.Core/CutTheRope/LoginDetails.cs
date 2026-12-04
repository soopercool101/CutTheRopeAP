using System.Globalization;
using System.IO;

namespace CutTheRope;

public class LoginDetails
{
    public const string GAME_SPEED_INFO =
        "The original PC release has game speed tied to framerate, which is fixed in this mod.\nThis setting is the percentage at which the game's speed runs, where 100 is equivalent to the mobile version.\nA value of 66 is roughly equivalent to the original PC port at 60 FPS.\n\nA speed of 100 or higher is generally recommended only for users with touch screens, as using a mouse makes certain levels very tricky otherwise.";

    
    public static void ReadLoginDetails(out string host, out string slot, out string password, out int gameSpeed)
    {
#if DEBUG
        // because why not make this the default
        host = "localhost:38281";
        slot = "sooperCutTheRope";
        password = string.Empty;
#else
        host = "archipelago.gg:";
        slot = "Player1";
        password = string.Empty;
#endif
        gameSpeed = 66;

        try
        {
            if (File.Exists(Variables.LoginDetailsFile))
            {
                var lines = File.ReadAllLines(Variables.LoginDetailsFile);
                host = lines[0];
                slot = lines[1];
                password = lines.Length > 2 ? lines[2] : string.Empty;
                gameSpeed = int.Parse(lines[3]); // If this throws an error, whatever
            }
            else
            {
                File.WriteAllLines(Variables.LoginDetailsFile, [host, slot, password, "100"]);
            }
        }
        catch
        {
            // ignored
        }
    }

    public static void SaveLoginDetails(string host, string slot, string password, int gameSpeed)
    {
        
        if (File.Exists(Variables.LoginDetailsFile))
            File.Delete(Variables.LoginDetailsFile);
        
        File.WriteAllLines(Variables.LoginDetailsFile,
        [
            host,
            slot,
            password,
            gameSpeed.ToString(CultureInfo.InvariantCulture)
        ]);
    }
}