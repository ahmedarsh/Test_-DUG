using System.Collections.Generic;
using ShadyInspector;
using UnityEngine;
using UnityEngine.Audio;

public enum SoundName
{
    LevelFail,SnakeExit ,LevelComplete, SnakeEnterStorage, Button , MainBGM, SnakeEntersHole, SnakeCollide
}
public enum VibrationType
{
    VibrationLight,VibrationMedium, VibrationHeavy,VibrationPeak, VibrationPop, VibrationFail, VibrationSuccess
}
public class SoundManager : MonoBehaviour
{
    [SerializeField] SoundSettings Settings;
    public static SoundManager Instance;
    [SerializeField] private int audioSourcePoolAmount = 5;
    private readonly List<AudioSource> _listOfAudioSources = new List<AudioSource>();

    private void Awake()
    {
        if (!Instance)
        {
            Instance = this;
            Settings.Initialize(this);
            DontDestroyOnLoad(gameObject);
        }
    }

    public void CreatePool()
    {
        var poolParent = new GameObject("AudioPool").transform;
        poolParent.SetParent(transform);
        for (int i = 0; i < audioSourcePoolAmount; i++)
        {
            var pool= new GameObject($"{i}_Pool", typeof(AudioSource));
            pool.transform.SetParent(poolParent, false);
            _listOfAudioSources.Add(pool.GetComponent<AudioSource>());
      
        }
    }

    AudioSource PoolSource(Sound sound)
    {
        var source = _listOfAudioSources.Find(s => !s.isPlaying);
        if (source)
        {
            source.clip = sound.audioClip;
            source.volume = sound.volume;
            source.pitch = sound.pitch;
            source.outputAudioMixerGroup = Settings.GetAudioMixerGroup(sound.type);
            return source;
        }
        return null;
    }

    // public void Register(Sound sound)
    // {
    //     GameObject g = new GameObject(sound.name.ToString(), typeof(AudioSource));
    //     g.transform.SetParent(transform, false);
    //     sound.source = g.GetComponent<AudioSource>();
    //     sound.source.clip = sound.audioClip;
    //     sound.source.volume = sound.volume;
    //     sound.source.pitch = sound.pitch;
    //     sound.source.loop = sound.loop;
    //     sound.source.outputAudioMixerGroup = Settings.GetAudioMixerGroup(sound.type);
    //     if (sound.playOnAwake) sound.source.Play();
    //     Settings.Add(sound);
    // }
    //
    // public void Register(SoundName soundName, AudioSource source, SoundType type)
    // {
    //     Sound sound = new Sound {name = soundName, type = type, audioClip = source.clip};
    //     sound.volume = sound.volume;
    //     sound.playOnAwake = source.playOnAwake;
    //     sound.source = source;
    //     sound.loop = source.loop;
    //     source.outputAudioMixerGroup = SourceOutputAudioMixerGroup(type);
    //     Settings.Add(sound);
    // }

    public AudioMixerGroup SourceOutputAudioMixerGroup(SoundType type)
    {
        return Settings.GetAudioMixerGroup(type);
    }

    public void Unregister(SoundName soundName)
    {
        Settings.Remove(Settings.Find(soundName));
    }
    

    [Button]
    public void Play(SoundName nameOfSound)
    {
        Sound s = Settings.Find(nameOfSound);
        if (s == null)
        {
            Debug.LogWarning("Sound: " + nameOfSound + " not found!");
            return;
        }

        if (s.usePool)
        {
            PoolSource(s)?.Play();
        }else
            s.source.Play();

       // s.source.mute = false;
        if (s.isVibration && Taptic.tapticOn)
        {
            PlayVibration(s.vibrationType);
        }
        
    }
    
 void PlayVibration(VibrationType type)
    {
        switch (type)
        {
            case VibrationType.VibrationLight:
                //Vibration.VibrateLight();
                Taptic.Light();
                break;
            case VibrationType.VibrationMedium:
                Taptic.Medium();
               // Vibration.VibrateMedium();
                break;
            case VibrationType.VibrationHeavy:
                Taptic.Heavy();
                //Vibration.VibrateHeavy();
                break;
            case VibrationType.VibrationPeak:
                Taptic.Heavy();
                break;
            case VibrationType.VibrationPop:
                Taptic.Vibrate();
                break;
            case VibrationType.VibrationFail:
                Taptic.Failure();
                break;
            case VibrationType.VibrationSuccess:
                Taptic.Success();
                break;
         
            default:
                print("Vibration not available");
                break;
        }
        
    }

    public void Play(SoundName nameOfSound, Vector3 position)
    {
        Sound s = Settings.Find(nameOfSound);
        if (s == null)
        {
            Debug.LogWarning("Sound: " + nameOfSound + " not found!");
            return;
        }

        s.source.Play();
        s.source.transform.position = position;
    }

    public void SetMute(bool value)
    {
        Settings.isMute = value;
    }

    public void PlayStopMusic(bool isActive)
    {
        if (isActive)
        {
            Play(SoundName.MainBGM);
        }
        else
        {
            Stop(SoundName.MainBGM);
        }
    }
    public void PlayStopAudio(bool isActive)
    {
        if (isActive)
        {
            foreach (var audio in Settings.SoundsList)
            {
                if(audio.name!=SoundName.MainBGM)
                    audio.source.mute = isActive;
            }
        }
        else
        {
            foreach (var audio in Settings.SoundsList)
            {
                if(audio.name!=SoundName.MainBGM)
                    audio.source.mute = isActive;
            }
        }
    }
    public void Stop(SoundName nameOfSound)
    {
        Sound s = Settings.Find(nameOfSound);
        if (s == null)
        {
            Debug.LogWarning("Sound: " + nameOfSound + " not found!");
            return;
        }

        if (s.source.isPlaying)
            s.source.Stop();
    }
}