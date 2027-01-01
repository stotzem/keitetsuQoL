using System.IO.Compression;
using Verse;

namespace KeitetsuQoL
{
    /// <summary>One switch per feature; all features are on by default.</summary>
    public class KeitetsuQoLSettings : ModSettings
    {
        public bool continueButton = true;
        public bool saveCompression = true;

        /// <summary>Also used when compressing existing saves in the load dialog.</summary>
        public CompressionLevel saveCompressionLevel = CompressionLevel.Optimal;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref continueButton, nameof(continueButton), true);
            Scribe_Values.Look(ref saveCompression, nameof(saveCompression), true);
            Scribe_Values.Look(ref saveCompressionLevel, nameof(saveCompressionLevel), CompressionLevel.Optimal);
        }
    }
}
