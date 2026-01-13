using System;
using ShadyInspector;
using UnityEngine;


[Serializable]
public class Sound
{
    [Space] [Space] [Title("Sounds")]
    public SoundName name;
    public SoundType type = SoundType.SFX;
    public AudioClip audioClip;
    [Switch]
    public bool usePool;
    [ShowIf("@this.usePool == false")] public bool loop = false;
    [ShowIf("@this.usePool == false")] public bool playOnAwake = false;
    
    //public bool playRandomClip = false;
    [SerializeField, Range(0, 1)] private float m_volume = 1;

    [SerializeField, Range(0.1f, 3)] private float m_pitch = 1;
    
    
    [Space] [Space] [Title("Vibrations")]
    
    public bool isVibration;

   [ShowIf("isVibration")] public VibrationType vibrationType;

public float volume
    {
        get => m_volume;
        set => m_volume = Mathf.Clamp01(value);
    }

   

    public float pitch
    {
        get => m_pitch;
        set => m_pitch = Mathf.Clamp(value, 0.1f, 3);
    }

    [HideInInspector] public AudioSource source;
}

public enum SoundType
{
    SFX,
    UI,
    Music
}