using UnityEngine;
using UnityEngine.UIElements;

namespace LastExit
{
    public sealed partial class LastExitGame
    {
        private AudioSource radio, effects;
        private float lastScratch = -1;
        private Stop enteredShop;
        private void StartRadio()
        {
            radio = gameObject.AddComponent<AudioSource>();
            effects = gameObject.AddComponent<AudioSource>();
            radio.playOnAwake = effects.playOnAwake = false;
            radio.loop = true;
            radio.clip = Resources.Load<AudioClip>("LastExit/Audio/road-radio");
            Mix();
            radio.Play();
            root.RegisterCallback<FocusInEvent>(e => { if (e.target is Button) Scratch(); });
            root.RegisterCallback<PointerOverEvent>(e =>
            {
                if (e.target is Button b && b.enabledInHierarchy) Scratch();
            });
            root.RegisterCallback<ChangeEvent<string>>(e => { if (e.target is DropdownField) Scratch(); });
        }
        private void Scratch()
        {
            if (Session != null || shift != null || transition || Time.unscaledTime - lastScratch < .14f) return;
            lastScratch = Time.unscaledTime;
            Cue("scratch", .16f);
        }
        private void Mix()
        {
            radio.volume = .115f * audioSource.volume;
            effects.volume = audioSource.volume;
            effects.mute = audioSource.mute;
            radio.mute = audioSource.mute || Session != null || preview != null;
        }
        private void Cue(string name, float level)
        {
            var clip = Resources.Load<AudioClip>("LastExit/Audio/" + name);
            if (clip != null) effects.PlayOneShot(clip, level);
        }
        private void EnterShop(Stop stop)
        {
            if (enteredShop == stop) return;
            enteredShop = stop;
            if (stop.shop == "press") Cue("press", .55f);
            else if (stop.shop == "music") Cue("bell", .48f);
            else if (stop.shop == "mart") { Cue("slide", .23f); Cue("chime", .28f); }
            else Cue("chime", .42f);
            screen.schedule.Execute(() =>
            {
                if (ScreenName == "shop" && enteredShop == stop) Cue("welcome", .48f);
            }).StartingIn(640);
        }
    }
}
