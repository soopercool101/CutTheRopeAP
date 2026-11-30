using System.Diagnostics;
using System.Globalization;
using CutTheRope;
using CutTheRope.archipelago;
using CutTheRope.Linux;
using CutTheRope.windows;
using Terminal.Gui.App;
using Terminal.Gui.Drawing;
using Terminal.Gui.Input;
using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;

if (Console.IsInputRedirected)
{
    var cmdline = await File.ReadAllTextAsync("/proc/self/cmdline");

    string[] terminalEmulators = ["x-terminal-emulator", "konsole", "kgx"];

    var extraArguments = new List<string>();
    var terminalEmulator = terminalEmulators.Select(SearchInPath).FirstOrDefault(terminal => terminal is not null);
    if (Environment.GetEnvironmentVariable("XDG_CURRENT_DESKTOP") == "gamescope")
    {
        // We are on Steam Deck Big Picture mode
        terminalEmulator = "/usr/bin/konsole";
        extraArguments.Add("--hide-toolbars");
        extraArguments.Add("--hide-menubar");
        extraArguments.Add("--hide-tabbar");
    }

    // Attempt to launch self in the terminal
    var proc = new Process();
    proc.StartInfo.FileName = terminalEmulator;
    foreach (var argument in extraArguments)
    {
        proc.StartInfo.ArgumentList.Add(argument);
    }

    proc.StartInfo.ArgumentList.Add("-e");
    proc.StartInfo.ArgumentList.Add(cmdline.Replace("\0", " "));
    proc.Start();
    return;
}

var platform = new LinuxPlatform();
Global.ScreenSizeManager = new ScreenSizeManager(2560, 1440, platform);

if (!ContentValidator.Validate(out var message))
{
    Console.WriteLine(message);
    return;
}

using var terminalApplication = Application.Create();
terminalApplication.Init();
terminalApplication.Keyboard.KeyBindings.Add(Key.C.WithCtrl, Command.Quit);

LoginDetails.ReadLoginDetails(out var uri, out var slotName, out var password, out var gameSpeed);

using var window = new Window()
{
    Title = "Cut The Rope - Connect to Archipelago"
};

var hostLabel = new Label()
{
    Text = "Archipelago Host and Port",
    X = 0,
    Y = 2,
};
window.Add(hostLabel);

var hostField = new TextField()
{
    X = 35,
    Y = 2,
    Width = Dim.Fill(),
    BorderStyle = LineStyle.None,
    Value = uri
};
window.Add(hostField);

var slotLabel = new Label()
{
    Text = "Archipelago Slot",
    X = 0,
    Y = 3,
};
window.Add(slotLabel);

var slotField = new TextField()
{
    X = 35,
    Y = 3,
    Width = Dim.Fill(),
    BorderStyle = LineStyle.None,
    Value = slotName
};
window.Add(slotField);

var passwordLabel = new Label()
{
    Text = "Archipelago Password (optional)",
    X = 0,
    Y = 4,
};
window.Add(passwordLabel);

var passwordField = new TextField()
{
    X = 35,
    Y = 4,
    Width = Dim.Fill(),
    BorderStyle = LineStyle.None,
    Value = password
};
window.Add(passwordField);

var speedLabel = new Label()
{
    Text = "Game Speed",
    X = 0,
    Y = 6,
};
window.Add(speedLabel);

var speedField = new TextField()
{
    X = 35,
    Y = 6,
    Width = 4,
    BorderStyle = LineStyle.None,
    Value = gameSpeed.ToString(CultureInfo.InvariantCulture)
};
window.Add(speedField);

var speedInfoLabel = new Label()
{
    Text = LoginDetails.GAME_SPEED_INFO,
    X = 40,
    Y = 6,
};
window.Add(speedInfoLabel);

var deathlinkLabel = new Label()
{
    Text = "DeathLink Override",
    X = 0,
    Y = 12
};
window.Add(deathlinkLabel);

var deathlinkOptions = new OptionSelector()
{
    Labels = ["Follow YAML", "Enabled", "Disabled"],
    Orientation = Orientation.Horizontal,
    Value = 0,
    X = 35,
    Y = 12
};
window.Add(deathlinkOptions);

var connectButton = new Button()
{
    Title = "Connect",
    X = 35,
    Y = 14
};
window.Add(connectButton);

var connectingLabel = new Label()
{
    Title = "",
    X = 50,
    Y = 14
};
window.Add(connectingLabel);

var exitButton = new Button()
{
    Title = "Exit",
    X = 35,
    Y = 16
};
window.Add(exitButton);

connectButton.Accepting += (_, _) => { Connect(); };
exitButton.Accepting += (_, _) => { terminalApplication.RequestStop(); };

window.KeyDown += (_, key) =>
{
    if (key == Key.Enter)
    {
        Connect();
        key.Handled = true;
    }
};

terminalApplication.Run(window);

if (ArchipelagoClient.Authenticated)
{
    using var game = new Game1(platform);
    game.Run();
}

return;

void Connect()
{
    if (!int.TryParse(speedField.Value, out var gameSpeed))
    {
        connectingLabel.Title = "Enter a valid game speed";
        return;
    }

    window.Enabled = false;
    connectingLabel.Title = "Connecting to Archipelago...";

    ArchipelagoClient.ServerData.Uri = hostField.Value ?? "";
    ArchipelagoClient.ServerData.SlotName = slotField.Value ?? "";
    ArchipelagoClient.ServerData.Password = passwordField.Value ?? "";
    Game1.GameSpeedMult = (double)gameSpeed / 100.0;

    Variables.DeathLinkOverride = deathlinkOptions.Value switch
    {
        0 => null,
        1 => true,
        2 => false,
        _ => throw new ArgumentOutOfRangeException()
    };

    Task.Run(async () =>
    {
        var connectResult = await Global.ApClient.Connect();

        terminalApplication.Invoke(() =>
        {
            window.Enabled = true;
            if (!connectResult.Successful)
            {
                connectingLabel.Title = ArchipelagoClient.ConnectionError;
            }
            else
            {
                LoginDetails.SaveLoginDetails(ArchipelagoClient.ServerData.Uri, ArchipelagoClient.ServerData.SlotName,
                    ArchipelagoClient.ServerData.Password, gameSpeed);
                terminalApplication.RequestStop();
            }
        });
    });
}

string? SearchInPath(string executable)
{
    return (Environment.GetEnvironmentVariable("PATH")?.Split(":") ?? [])
        .SelectMany(pathEntry =>
        {
            try
            {
                return Directory.EnumerateFiles(pathEntry);
            }
            catch (DirectoryNotFoundException)
            {
                return [];
            }
        })
        .Where(entry => Path.GetFileName(entry) == executable)
        .Where(file =>
        {
            var permissions = File.GetUnixFileMode(file);
            return (permissions & UnixFileMode.OtherExecute) != 0;
        })
        .FirstOrDefault();
}