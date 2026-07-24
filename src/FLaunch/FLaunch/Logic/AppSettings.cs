using System.Drawing;
using System.Runtime.Serialization;

namespace FLaunch.Logic
{
    /// <summary>
    /// SettingEntity
    /// </summary>
    [DataContract]
    internal class AppSettings
    {
        /// <summary>
        /// Window location X
        /// </summary>
        [DataMember(Name = "x")]
        public int X { get; set; }

        /// <summary>
        /// Window location Y
        /// </summary>
        [DataMember(Name = "y")]
        public int Y { get; set; }

        /// <summary>
        /// Window width
        /// </summary>
        [DataMember(Name = "width")]
        public int Width { get; set; }

        /// <summary>
        /// Window height
        /// </summary>
        [DataMember(Name = "height")]
        public int Height { get; set; }

        /// <summary>
        /// Location
        /// </summary>
        internal Point WindowLocation
        {
            get { return new Point(X, Y); }
            set { X = value.X; Y = value.Y; }
        }

        /// <summary>
        /// Size
        /// </summary>
        internal Size WindowSize
        {
            get { return new Size(Width, Height); }
            set { Width = value.Width; Height = value.Height; }
        }
    }
}
