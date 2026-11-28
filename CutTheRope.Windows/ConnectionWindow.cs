using System;
using System.Globalization;
using System.IO;
using System.Windows.Forms;
using Archipelago.MultiClient.Net;
using CutTheRope.windows;

namespace CutTheRope.archipelago
{
    public partial class ConnectionWindow : Form
    {
        public ConnectionWindow()
        {
            InitializeComponent();
            toolTip1.SetToolTip(numericUpDown1, LoginDetails.GAME_SPEED_INFO);
            toolTip1.SetToolTip(label5, LoginDetails.GAME_SPEED_INFO);
            toolTip1.SetToolTip(checkBox1, "If fully checked, DeathLink will be turned on, ignoring the SlotData value. If unchecked, DeathLink will be turned off, ignoring the SlotData value.");

            LoginDetails.ReadLoginDetails(out var uri, out var slotName, out var password, out var gameSpeed);
            textBox1.Text = ArchipelagoClient.ServerData.Uri = uri;
            textBox2.Text = ArchipelagoClient.ServerData.SlotName = slotName;
            textBox3.Text = ArchipelagoClient.ServerData.Password = password;
            numericUpDown1.Value = Math.Clamp(gameSpeed, numericUpDown1.Minimum, numericUpDown1.Maximum);
        }

        private void button1_Click(object sender, EventArgs e)
        {
            ArchipelagoClient.ServerData.Uri = textBox1.Text;
            ArchipelagoClient.ServerData.SlotName = textBox2.Text;
            ArchipelagoClient.ServerData.Password = textBox3.Text;
            Game1.GameSpeedMult = (double)numericUpDown1.Value / 100.0;
            Global.ApClient.Connect().ContinueWith((Action<Task<LoginResult>>) (loginResult =>
            {
                var result = loginResult.Result;
                Invoke(() =>
                {
                    if (result.Successful)
                    {
                        DialogResult = DialogResult.OK;
                        LoginDetails.SaveLoginDetails(ArchipelagoClient.ServerData.Uri, ArchipelagoClient.ServerData.SlotName, ArchipelagoClient.ServerData.Password, (int)numericUpDown1.Value);
                        Close();
                    }
                    else
                    {
                        MessageBox.Show(
                            ArchipelagoClient.ConnectionError,
                            "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                });
            }));
        }

        private void checkBox1_CheckedChanged(object sender, EventArgs e)
        {
            switch (checkBox1.CheckState)
            {
                case CheckState.Checked:
                    Variables.DeathLinkOverride = true;
                    break;
                case CheckState.Unchecked:
                    Variables.DeathLinkOverride = false;
                    break;
                case CheckState.Indeterminate:
                    Variables.DeathLinkOverride = null;
                    break;
            }
        }
    }
}
