using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Formatters.Binary;
using System.Xml.Serialization;

namespace XferSuite.Apps.Camera
{
    // Stays [Serializable] with the same fields so layouts saved by older versions can be read once
    [Serializable]
    public class CameraLayout
    {
        public enum RotateFlipTypeSubset
        {
            RotateNoneFlipNone,
            Rotate90FlipNone,
            Rotate180FlipNone,
            Rotate270FlipNone,
            RotateNoneFlipX,
            Rotate90FlipX,
            RotateNoneFlipY,
            Rotate90FlipY,
        }
        public string CamID { get; set; } = string.Empty;
        public bool ShowListView { get; set; } = true;
        public bool ShowCrosshair { get; set; } = false;
        [XmlIgnore]
        public Color CrosshairColor { get; set; } = Color.LawnGreen;
        public RotateFlipTypeSubset RotateFlipType { get; set; } = RotateFlipTypeSubset.RotateNoneFlipNone;
        public Size WindowSize { get; set; } = Size.Empty;
        public Point WindowLocation { get; set; } = Point.Empty;

        /// <summary>CrosshairColor for the XML file, which can't hold a Color. Has no field of its own.</summary>
        [XmlElement("CrosshairColor")]
        public int CrosshairArgb
        {
            get => CrosshairColor.ToArgb();
            set => CrosshairColor = Color.FromArgb(value);
        }

        #region Saving and loading

        /// <summary>The folder XferPrint keeps its layouts in, on tool PCs</summary>
        private const string XferPrintLayouts = @"C:\XferPrint\Data\Log\Layouts";
        private const string FileName = "XferSuiteCamera";

        /// <summary>Where the layout is saved: next to XferPrint's layouts if there are any, otherwise in local app data</summary>
        public static string SavePath => Path.Combine(
            Directory.Exists(XferPrintLayouts)
                ? XferPrintLayouts
                : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "XferSuite"),
            FileName + ".xml");

        /// <summary>The binary layout file written by older versions</summary>
        public static string LegacyPath => Path.Combine(XferPrintLayouts, FileName + ".bin");

        /// <returns>The saved layout, the older binary layout if there is no saved one yet, or null if there is neither</returns>
        public static CameraLayout Load(string path, string legacyPath)
        {
            try
            {
                if (File.Exists(path))
                    using (FileStream stream = File.OpenRead(path))
                        return (CameraLayout)new XmlSerializer(typeof(CameraLayout)).Deserialize(stream);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException
                || ex is InvalidOperationException || ex is InvalidCastException)
            {
                // An unreadable layout is the same as none
                return null;
            }
            return LoadLegacy(legacyPath);
        }

        /// <returns>The older binary layout, or null if there is none or it can't be read</returns>
        private static CameraLayout LoadLegacy(string legacyPath)
        {
            try
            {
                if (File.Exists(legacyPath))
                    using (FileStream stream = File.OpenRead(legacyPath))
                        return (CameraLayout)new BinaryFormatter { Binder = new LayoutBinder() }.Deserialize(stream);
            }
            catch (Exception)
            {
                // BinaryFormatter can throw almost anything on a damaged file, and that file is
                // only ever read, never repaired, so any failure means there is no layout
            }
            return null;
        }

        /// <returns>True if the layout was saved</returns>
        public bool Save(string path)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                using (FileStream stream = File.Create(path)) // Truncates, unlike File.OpenWrite
                    new XmlSerializer(typeof(CameraLayout)).Serialize(stream, this);
                return true;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                return false;
            }
        }

        /// <summary>Lets the binary layout file create only the types a layout is made of</summary>
        private sealed class LayoutBinder : SerializationBinder
        {
            private static readonly Type[] Allowed =
            {
                typeof(CameraLayout), typeof(RotateFlipTypeSubset), typeof(Color), typeof(Size), typeof(Point)
            };

            public override Type BindToType(string assemblyName, string typeName)
            {
                Type type = Allowed.FirstOrDefault(t => t.FullName == typeName);
                if (type == null) throw new SerializationException($"A camera layout can't contain {typeName}");
                return type;
            }
        }

        #endregion
    }
}