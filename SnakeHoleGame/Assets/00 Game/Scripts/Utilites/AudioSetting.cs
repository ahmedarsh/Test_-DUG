public class AudioSetting : ButtonToggleBase
{
    private SoundManager _soundManager;

    private void Awake()
    {
        if (FindObjectOfType<SoundManager>())
            _soundManager = FindObjectOfType<SoundManager>();
    }

    protected override void OnOnSelected()
    {
        if (_soundManager)
            _soundManager.PlayStopAudio(true);
    }

    protected override void OnOffSelected()
    {
        if (_soundManager)
            _soundManager.PlayStopAudio(false);
    }
}
