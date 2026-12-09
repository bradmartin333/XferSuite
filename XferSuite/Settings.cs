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

            CheckingForUpdates = true;
            if (BtnCheckForUpdates.BackColor == Color.PaleTurquoise)
            {
                try
                {
                    await PerformUpdate();
                    Application.Exit();
                    return;
                }
                catch (Exception)
                {
                    System.Diagnostics.Process.Start(ReleasesUrl);
                }
            }
            BtnCheckForUpdates.Text = "Checking For Updates...";
            BtnCheckForUpdates.BackColor = Color.White;
            try
            {
                // The network request runs in the background so a slow connection can't freeze the UI.
                // Everything after the await runs back on the UI thread.
                LatestRelease = await Task.Run(() => GetLatestRelease());
                string mostRecentVersion = LatestRelease.TagName;
                if (IsNewer(mostRecentVersion, MainMenu.MajorVersion, MainMenu.MinorVerson))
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

        /// <summary>Opened when the installer can't be downloaded or checked, so it can be downloaded by hand</summary>
        private const string ReleasesUrl = @"https://github.com/bradmartin333/XferSuite/releases/latest";

        /// <summary>
        /// Whether a release tag such as "v5.1" is a newer version than this app. Only major and minor
        /// are compared, because that is all the app's version holds: a tag like "v5.0.1" is the same
        /// version as 5.0, so installing it can't leave the app asking to update forever.
        /// </summary>
        /// <remarks>Throws if the tag isn't a version</remarks>
        internal static bool IsNewer(string tag, int major, int minor)
        {
            Version latest = Version.Parse(tag.Trim().TrimStart('v', 'V'));
            return new Version(latest.Major, latest.Minor) > new Version(major, minor);
        }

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
        /// The download and the hash run in the background, and the button shows the progress.
        /// </summary>
        private async Task PerformUpdate()
        {
            string tempPath = Path.Combine(Path.GetTempPath(), SetupName);
            string expectedHash;
            BtnCheckForUpdates.Text = "Downloading Update...";
            using (WebClient web = new WebClient())
            {
                web.Headers.Add("User-Agent: Other");
                // The .sha256 file is "<hex hash>  XferSuiteSetup.exe"
                expectedHash = (await web.DownloadStringTaskAsync(GetAssetUrl(SetupName + ".sha256")))
                    .Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                    .FirstOrDefault();
                web.Headers[HttpRequestHeader.UserAgent] = "Other"; // Set again in case the first request cleared it
                // Progress events are raised on the UI thread, because the download was started there
                web.DownloadProgressChanged += (sender, e) =>
                    BtnCheckForUpdates.Text = $"Downloading Update... {e.ProgressPercentage}%";
                await web.DownloadFileTaskAsync(GetAssetUrl(SetupName), tempPath);
            }

            BtnCheckForUpdates.Text = "Checking Download...";
            string actualHash = await Task.Run(() =>
            {
                using (SHA256 sha = SHA256.Create())
                using (FileStream file = File.OpenRead(tempPath))
                {
                    return BitConverter.ToString(sha.ComputeHash(file)).Replace("-", "");
                }
            });

            if (string.IsNullOrEmpty(expectedHash) || !string.Equals(expectedHash, actualHash, StringComparison.OrdinalIgnoreCase))
            {
                File.Delete(tempPath);
                throw new InvalidDataException("The downloaded installer doesn't match the release's SHA-256");
            }
            // Starting a newly downloaded exe can take seconds while antivirus scans it
            BtnCheckForUpdates.Text = "Starting Installer...";
            await Task.Run(() => System.Diagnostics.Process.Start(tempPath));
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
