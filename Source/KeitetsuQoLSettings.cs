using Verse;

namespace KeitetsuQoL
{
    /// <summary>One switch per feature; all features are on by default.</summary>
    public class KeitetsuQoLSettings : ModSettings
    {
        public bool continueButton = true;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref continueButton, nameof(continueButton), true);
        }
    }
}
