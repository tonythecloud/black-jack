using System;
using System.Collections.Generic;
using Godot;

namespace BlackjackGodot;

/// <summary>
/// Manages background casino lounge music and pooled low-latency SFX for Socket Jack 21.
/// Works out-of-the-box in Godot 4 (.NET / C#) with mute toggles for music and sound effects.
/// </summary>
public partial class AudioManager : Node
{
    private const int SfxPoolSize = 6;
    private const float DefaultMusicVolumeDb = -12.0f;
    private const float DefaultSfxVolumeDb = -4.0f;

    private AudioStreamPlayer _musicPlayer = null!;
    private readonly List<AudioStreamPlayer> _sfxPlayers = [];
    private int _nextSfxIndex;

    private AudioStream? _musicStream;
    private AudioStream? _chipSfx;
    private AudioStream? _cardSfx;
    private AudioStream? _clickSfx;
    private AudioStream? _seatJoinSfx;
    private AudioStream? _winSfx;
    private AudioStream? _blackjackSfx;
    private AudioStream? _loseSfx;
    private AudioStream? _pushSfx;

    public bool IsMusicMuted { get; private set; }
    public bool IsSfxMuted { get; private set; }

    public override void _Ready()
    {
        _musicStream = LoadStream("res://assets/audio/casino_lounge.ogg");
        _chipSfx = LoadStream("res://assets/audio/chip_clink.wav");
        _cardSfx = LoadStream("res://assets/audio/card_deal.wav");
        _clickSfx = LoadStream("res://assets/audio/button_click.wav");
        _seatJoinSfx = LoadStream("res://assets/audio/seat_join.wav");
        _winSfx = LoadStream("res://assets/audio/win.wav");
        _blackjackSfx = LoadStream("res://assets/audio/blackjack.wav");
        _loseSfx = LoadStream("res://assets/audio/lose.wav");
        _pushSfx = LoadStream("res://assets/audio/push.wav");

        _musicPlayer = new AudioStreamPlayer
        {
            Name = "MusicPlayer",
            Stream = _musicStream,
            VolumeDb = DefaultMusicVolumeDb
        };
        if (_musicStream is AudioStreamOggVorbis ogg)
        {
            ogg.Loop = true;
        }
        _musicPlayer.Finished += OnMusicFinished;
        AddChild(_musicPlayer);

        for (int i = 0; i < SfxPoolSize; i++)
        {
            AudioStreamPlayer sfx = new()
            {
                Name = $"SfxPlayer{i}",
                VolumeDb = DefaultSfxVolumeDb
            };
            AddChild(sfx);
            _sfxPlayers.Add(sfx);
        }

        if (_musicStream is not null && !IsMusicMuted)
        {
            _musicPlayer.Play();
        }
    }

    public bool ToggleMusic()
    {
        IsMusicMuted = !IsMusicMuted;
        if (IsMusicMuted)
        {
            _musicPlayer.Stop();
        }
        else if (_musicStream is not null && !_musicPlayer.Playing)
        {
            _musicPlayer.Play();
        }
        return !IsMusicMuted;
    }

    public bool ToggleSfx()
    {
        IsSfxMuted = !IsSfxMuted;
        return !IsSfxMuted;
    }

    public void PlayChip() => PlaySfx(_chipSfx, pitchMin: 0.95f, pitchMax: 1.07f);
    public void PlayCard() => PlaySfx(_cardSfx, pitchMin: 0.94f, pitchMax: 1.06f);
    public void PlayClick() => PlaySfx(_clickSfx, pitchMin: 0.98f, pitchMax: 1.03f);
    public void PlaySeatJoin() => PlaySfx(_seatJoinSfx);
    public void PlayWin() => PlaySfx(_winSfx);
    public void PlayBlackjack() => PlaySfx(_blackjackSfx);
    public void PlayLose() => PlaySfx(_loseSfx);
    public void PlayPush() => PlaySfx(_pushSfx);

    private void OnMusicFinished()
    {
        if (!IsMusicMuted && _musicStream is not null)
        {
            _musicPlayer.Play();
        }
    }

    private void PlaySfx(AudioStream? stream, float pitchMin = 1.0f, float pitchMax = 1.0f)
    {
        if (IsSfxMuted || stream is null || _sfxPlayers.Count == 0)
        {
            return;
        }

        AudioStreamPlayer player = _sfxPlayers[_nextSfxIndex];
        _nextSfxIndex = (_nextSfxIndex + 1) % _sfxPlayers.Count;

        player.Stream = stream;
        player.PitchScale = Math.Abs(pitchMax - pitchMin) < 0.001f
            ? 1.0f
            : (float)GD.RandRange(pitchMin, pitchMax);
        player.Play();
    }

    private static AudioStream? LoadStream(string path)
    {
        return ResourceLoader.Exists(path) ? ResourceLoader.Load<AudioStream>(path) : null;
    }
}
