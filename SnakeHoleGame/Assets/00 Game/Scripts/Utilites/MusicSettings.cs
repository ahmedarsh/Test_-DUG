using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MusicSettings : ButtonToggleBase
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
            _soundManager.PlayStopMusic(false);
    }

    protected override void OnOffSelected()
    {
        if (_soundManager)
            _soundManager.PlayStopMusic(true);
    }
}
