using System;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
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
                LatestRelease = await Task.Run(() => GetLatestRelease());
                string mostRecentVersion = LatestRelease.TagName;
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

            [DataMember(Name = "assets")]
            public GitHubAsset[] Assets { get; set; }
        }

        [DataContract]
        private class GitHubAsset
        {
            [DataMember(Name = "name")]
            public string Name { get; set; }

            [DataMember(Name = "browser_download_url")]
            public string DownloadUrl { get; set; }
        }

        private const string SetupName = "XferSuiteSetup.exe";

        /// <summary>The release found by the last update check, whose installer PerformUpdate downloads</summary>
        private GitHubRelease LatestRelease;

        /// <returns>The latest published GitHub release, with its tag (e.g. "v4.11") and assets</returns>
        private static GitHubRelease GetLatestRelease()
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
                return release;
            }
        }

        /// <summary>
        /// Downloads the installer attached to the latest release, checks it against the release's
        /// published SHA-256, and runs it. Throws if the hash is missing or doesn't match.
        /// </summary>
        private void PerformUpdate()
        {
            string tempPath = Path.Combine(Path.GetTempPath(), SetupName);
            string expectedHash;
            using (WebClient web = new WebClient())
            {
                web.Headers.Add("User-Agent: Other");
                // The .sha256 file is "<hex hash>  XferSuiteSetup.exe"
                expectedHash = web.DownloadString(GetAssetUrl(SetupName + ".sha256"))
                    .Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                    .FirstOrDefault();
                web.DownloadFile(GetAssetUrl(SetupName), tempPath);
            }

            string actualHash;
            using (SHA256 sha = SHA256.Create())
            using (FileStream file = File.OpenRead(tempPath))
            {
                actualHash = BitConverter.ToString(sha.ComputeHash(file)).Replace("-", "");
            }

            if (string.IsNullOrEmpty(expectedHash) || !string.Equals(expectedHash, actualHash, StringComparison.OrdinalIgnoreCase))
            {
                File.Delete(tempPath);
                throw new InvalidDataException("The downloaded installer doesn't match the release's SHA-256");
            }
            System.Diagnostics.Process.Start(tempPath);
        }

        /// <returns>Download URL of the named asset of the latest release</returns>
        private string GetAssetUrl(string name)
        {
            string url = LatestRelease?.Assets?.FirstOrDefault(a => a.Name == name)?.DownloadUrl;
            if (string.IsNullOrEmpty(url)) throw new InvalidDataException($"The latest release has no {name}");
            return url;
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
