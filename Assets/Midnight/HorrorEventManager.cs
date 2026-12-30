using UnityEngine;

public class HorrorEventManager : MonoBehaviour
{
    [SerializeField] float interval = 24;
    [SerializeField] float powerLoss = .22f;
    MidnightGame game;
    AudioSource sound, heart;
    AudioClip tick, pulse;
    Light sky;
    float normal, next, storm, clock, beat;
    bool outage;
    public void Init(MidnightGame owner, Light sun)
    {
        game = owner; sky = sun; normal = sun ? sun.intensity : 1;
        sound = gameObject.AddComponent<AudioSource>();
        heart = gameObject.AddComponent<AudioSource>();
        tick = Tone("Escapement", 860, 72, .08f); pulse = Tone("Heartbeat", 59, 14, .48f);
        next = Time.time + 12;
    }
    static AudioClip Tone(string title, float hz, float decay, float duration)
    {
        const int rate = 22050;
        int size = (int)(duration * rate);
        float[] data = new float[size];
        for (int i = 0; i < size; i++)
        {
            float t = i / (float)rate;
            float Wave(float s) => s < 0 ? 0 : Mathf.Sin(6.28318f * hz * s) * Mathf.Exp(-decay * s);
            data[i] = Wave(t) + (hz < 100 ? .68f * Wave(t - .19f) : 0);
        }
        var clip = AudioClip.Create(title, size, 1, rate, false); clip.SetData(data, 0); return clip;
    }
    public void Tick(bool dark, float distance, float gain, float brightness)
    {
        float t = Time.time;
        if (t > clock) { sound.PlayOneShot(tick, gain * .14f); clock = t + 1; }
        if (distance < 4 && t > beat) { beat = t + .5f + distance * .12f; heart.PlayOneShot(pulse, gain * .75f); }
        if (t > next) { storm = .32f; next = t + Random.Range(.7f, 1.4f) * interval; sound.PlayOneShot(game.sounds[4], gain * .25f); }
        storm = Mathf.Max(0, storm - Time.deltaTime);
        if (sky) sky.intensity = normal * brightness * (dark ? powerLoss : 1) + (storm > .25f || storm > .08f && storm < .14f ? 1.7f : 0);
        if (dark != outage) { outage = dark; sound.PlayOneShot(game.sounds[4], gain); }
    }
}
