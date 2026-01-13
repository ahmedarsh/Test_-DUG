public class VibrationSetting : ButtonToggleBase
{
    protected override void OnOnSelected()
    {
       // Vibration.MuteVibration = true;
        Taptic.tapticOn = false;
    }

    protected override void OnOffSelected()
    {
      //  Vibration.MuteVibration = false;
        Taptic.tapticOn = true;
    }
}