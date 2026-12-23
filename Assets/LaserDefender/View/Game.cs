using System;
using Kit;
using UnityEngine;

namespace LaserDefender
{
    /// <summary>Connects the page, the fingers and the speaker to the rules, and the rules to a look.</summary>
    [RequireComponent(typeof(Camera), typeof(AudioListener))]
    public sealed class Game : MonoBehaviour
    {
        private const string BestKey = "best", MutedKey = "muted";
        private const float MusicVolume = 0.45f;

        [SerializeField] private Look look;
        [SerializeField] private Shader paint;

        private Stage stage;
        private Painter painter;
        private Speaker speaker;
        private Vector2Int screen;
        private bool pressIsForButton, probed;

        private View View
        {
            get
            {
                var field = stage.Session.Battle.Field;
                return View.Fit(screen.x, screen.y, field.Width, field.Height);
            }
        }

        private void Awake()
        {
            screen = new Vector2Int(Screen.width, Screen.height);
            var calm = WebPage.ReducedMotion;
            var words = WebPage.Query("lang") == "en" ? Words.En : Words.Zh;
            var seed = (uint)DateTime.Now.Ticks;
            var session = new Session(Levels.All, Field.Fit(screen.x, screen.y), seed, PlayerPrefs.GetInt(BestKey), calm);
            stage = new Stage(session, words, calm) { Touch = Input.touchSupported, Muted = PlayerPrefs.GetInt(MutedKey) == 1 };
            painter = new Painter(paint);
            speaker = new Speaker(gameObject) { Muted = stage.Muted };
            foreach (What what in Enum.GetValues(typeof(What))) speaker.Prepare(Sounds.For(what));
            speaker.Prepare(Sounds.Music, loop: true);
            probed = WebPage.Query("probe") != null;
            WebPage.SleepWhenHidden();
        }

        private void OnDestroy() => painter.Dispose();

        private void Update()
        {
            FollowScreen();
            var controls = ReadControls(out var press);
            stage.Advance(Time.unscaledDeltaTime, controls, press);
            if (press) speaker.PlayMusic(Sounds.Music, MusicVolume);
            PlaySounds();
            if (probed) WebPage.ShareState(Probe.Describe(stage.Session));
        }

        private void OnPostRender() => painter.Paint(View, () => look.Draw(painter, stage));

        private void FollowScreen()
        {
            var now = new Vector2Int(Screen.width, Screen.height);
            if (now == screen) return;
            screen = now;
            stage.Session.Resize(Field.Fit(now.x, now.y));
        }

        private Controls ReadControls(out bool press)
        {
            if (Input.GetKeyDown(KeyCode.M)) ToggleSound();
            var pointer = Pointer.Read();
            View.ToField(pointer.At.x, pointer.At.y, out var x, out var y);
            if (pointer.Began)
            {
                stage.Touch = pointer.Touch;
                pressIsForButton = MuteButton.Holds(View, x, y);
                if (pressIsForButton) ToggleSound();
            }
            var held = pointer.Held && !pressIsForButton;
            press = pointer.Began && !pressIsForButton || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return);
            var fire = held || Input.GetKey(KeyCode.Space);
            return held ? new Controls(target: x, fire: true) : new Controls(Steer(), fire: fire);
        }

        private static float Steer()
        {
            var left = Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A);
            var right = Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D);
            return (right ? 1f : 0f) - (left ? 1f : 0f);
        }

        private void ToggleSound()
        {
            stage.Muted = speaker.Muted = !speaker.Muted;
            PlayerPrefs.SetInt(MutedKey, stage.Muted ? 1 : 0);
            PlayerPrefs.Save();
        }

        private void PlaySounds()
        {
            What? last = null;
            foreach (var happening in stage.Session.Happenings)
            {
                // The five bolts of a fan are one sound.
                if (happening.What != last) speaker.Play(Sounds.For(happening.What));
                last = happening.What;
                if (happening.What != What.LevelCleared && happening.What != What.LevelLost) continue;
                PlayerPrefs.SetInt(BestKey, stage.Session.Score.Best);
                PlayerPrefs.Save();
            }
        }
    }
}
