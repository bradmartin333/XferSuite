using System;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace XferSuite
{
    public partial class Settings : Form
    {
        private bool UpdateFound = false;
        private bool CheckingForUpdates = false;

        public Settings()
        {
            InitializeComponent();
            PropertyGrid.BrowsableAttributes = new AttributeCollection(new CategoryAttribute("User Parameters"));
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Hide();
            }
            base.OnFormClosing(e);
        }

        public async void CheckForUpdates()
        {
            if (CheckingForUpdates) return;

            if (BtnCheckForUpdates.BackColor == Color.PaleTurquoise)
            {
                try
                {
                    PerformUpdate();
                    Application.Exit();
                    return;
                }
                catch (Exception)
                {
                    System.Diagnostics.Process.Start(@"https://bradmartin333.github.io/utility/XferSuite");
                }
            }
            CheckingForUpdates = true;
            BtnCheckForUpdates.Text = "Checking For Updates...";
            BtnCheckForUpdates.BackColor = Color.White;
            try
            {
                int thisMajorVersion = MainMenu.MajorVersion;
                int thisMinorVersion = MainMenu.MinorVerson;
                // The network request runs in the background so a slow connection can't freeze the UI.
                // Everything after the await runs back on the UI thread.
                string mostRecentVersion = await Task.Run(() => GetMostRecentVersion());
                int mostRecentMajorVersion = int.Parse(mostRecentVersion.Replace("v", "").Split('.').First());
                int mostRecentMinorVersion = int.Parse(mostRecentVersion.Replace("v", "").Split('.').Last());
                if (mostRecentMajorVersion > thisMajorVersion || (mostRecentMajorVersion >= thisMajorVersion && mostRecentMinorVersion > thisMinorVersion))
                {
                    BtnCheckForUpdates.Text = $"Click here to update to {mostRecentVersion}";
                    BtnCheckForUpdates.BackColor = Color.PaleTurquoise;
                    MainMenu mainMenu = Application.OpenForms.OfType<MainMenu>().First();
                    if (!UpdateFound) mainMenu.btnSettings.BackgroundImage = Properties.Resources.UpdateAvailable;
                    UpdateFound = true;
                }
                else
                {
                    BtnCheckForUpdates.Text = "Up To Date";
                    BtnCheckForUpdates.BackColor = Color.LightGreen;
                }
            }
            catch (Exception)
            {
                BtnCheckForUpdates.Text = "Check Network Connection";
                BtnCheckForUpdates.BackColor = Color.LightYellow;
            }
            finally
            {
                CheckingForUpdates = false;
            }
        }

        [DataContract]
        private class GitHubRelease
        {
            [DataMember(Name = "tag_name")]
            public string TagName { get; set; }
        }

        /// <returns>Tag of the latest published GitHub release, e.g. "v4.11"</returns>
        private static string GetMostRecentVersion()
        {
            string data;
            using (WebClient web = new WebClient())
            {
                web.Headers.Add("User-Agent: Other");
                data = web.DownloadString(@"https://api.github.com/repos/bradmartin333/XferSuite/releases/latest");
            }
            using (MemoryStream stream = new MemoryStream(Encoding.UTF8.GetBytes(data)))
            {
                GitHubRelease release = (GitHubRelease)new DataContractJsonSerializer(typeof(GitHubRelease)).ReadObject(stream);
                if (string.IsNullOrEmpty(release?.TagName)) throw new InvalidDataException("No tag_name in latest release");
                return release.TagName;
            }
        }

        private void PerformUpdate()
        {
            string tempPath = Path.GetTempPath() + "XferSuiteSetup.exe";
            using (WebClient web = new WebClient())
            {
                web.Headers.Add("User-Agent: Other");
                web.DownloadFile(@"https://github.com/bradmartin333/XferSuite/raw/master/Setup/XferSuiteSetup.exe", tempPath);
            }
            System.Diagnostics.Process.Start(tempPath);
        }

        private void BtnCheckForUpdates_Click(object sender, EventArgs e)
        {
            CheckForUpdates();
        }

        private void BtnViewLicense_Click(object sender, EventArgs e)
        {
            Form form = new Form()
            {
                Text = "XferSuite Licenses",
                Icon = Icon
            };
            RichTextBox textBox = new RichTextBox
            {
                Dock = DockStyle.Fill,
                Text = Properties.Resources.LicenseInfo.ToString()
            };
            form.Controls.Add(textBox);
            form.Show();
        }

        private void BtnViewDocs_Click(object sender, EventArgs e)
        {
            System.Diagnostics.Process.Start(@"https://github.com/bradmartin333/XferSuite/wiki");
        }
    }
}
