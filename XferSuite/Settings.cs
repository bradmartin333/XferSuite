using System;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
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
                catch (Exception ex)
                {
                    string reason = ex is InvalidDataException
                        ? "The downloaded installer did not match its published SHA-256 checksum, so it was not run."
                        : "The installer could not be downloaded.";
                    MessageBox.Show($"{reason} The releases page will open so you can download the update yourself.", "XferSuite Update");
                    // Opening the page can fail too, such as with no default browser. It must not
                    // stop the check below, which lets the button be clicked again.
                    try { System.Diagnostics.Process.Start(ReleasesUrl); }
                    catch (Exception)
                    {
                        MessageBox.Show($"The page could not be opened. Download the update from {ReleasesUrl}", "XferSuite Update");
                    }
                }
            }
            BtnCheckForUpdates.Text = "Checking For Updates...";
            BtnCheckForUpdates.BackColor = Color.White;
            try
            {
                // The request is asynchronous so a slow connection can't freeze the UI.
                // Everything after the await runs back on the UI thread.
                LatestTag = await GetLatestTag();
                string mostRecentVersion = LatestTag;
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
            catch (WebException ex) when (ex.Status != WebExceptionStatus.ProtocolError)
            {
                // No answer from GitHub: no connection, a DNS failure or a timeout
                BtnCheckForUpdates.Text = "Check Network Connection";
                BtnCheckForUpdates.BackColor = Color.LightYellow;
            }
            catch (Exception)
            {
                // GitHub answered with an error, or with a release that isn't a version
                BtnCheckForUpdates.Text = "Update Check Failed";
                BtnCheckForUpdates.BackColor = Color.LightYellow;
            }
            finally
            {
                CheckingForUpdates = false;
            }
        }

        private const string SetupName = "XferSuiteSetup.exe";

        private const string RepoUrl = @"https://github.com/bradmartin333/XferSuite";

        /// <summary>
        /// Redirects to the latest release's page. Also opened when the installer can't be downloaded
        /// or checked, so it can be downloaded by hand.
        /// </summary>
        private const string ReleasesUrl = RepoUrl + "/releases/latest";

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

        /// <summary>The tag of the release found by the last update check, whose installer PerformUpdate downloads</summary>
        private string LatestTag;

        /// <summary>
        /// The tag of the latest published release (e.g. "v4.11"), read from where the latest release
        /// page redirects to. This doesn't use the GitHub API, which allows only 60 requests an hour
        /// from each IP address, shared by every computer behind it.
        /// </summary>
        private static async Task<string> GetLatestTag()
        {
            HttpWebRequest request = WebRequest.CreateHttp(ReleasesUrl);
            request.Method = "HEAD";
            request.AllowAutoRedirect = false;
            request.UserAgent = "XferSuite";
            using (WebResponse response = await request.GetResponseAsync())
                return TagFromReleaseUrl(response.Headers[HttpResponseHeader.Location]);
        }

        /// <returns>The tag in a release page's URL, such as "v4.11" in ".../releases/tag/v4.11"</returns>
        /// <remarks>Throws if the URL isn't a release page</remarks>
        internal static string TagFromReleaseUrl(string url)
        {
            const string marker = "/releases/tag/";
            int start = url?.IndexOf(marker, StringComparison.Ordinal) ?? -1;
            if (start < 0) throw new InvalidDataException($"The latest release redirected to {url ?? "nowhere"}");
            string tag = Uri.UnescapeDataString(url.Substring(start + marker.Length).Split('?', '#', '/')[0]);
            if (string.IsNullOrEmpty(tag)) throw new InvalidDataException($"No release tag in {url}");
            return tag;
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

        /// <returns>
        /// Download URL of the named asset of the release found by the update check. It names the tag,
        /// rather than the latest release, so the installer and its hash come from the same release
        /// even if another is published in between.
        /// </returns>
        private string GetAssetUrl(string name)
        {
            if (string.IsNullOrEmpty(LatestTag)) throw new InvalidOperationException("No release has been found yet");
            return $"{RepoUrl}/releases/download/{Uri.EscapeDataString(LatestTag)}/{name}";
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
