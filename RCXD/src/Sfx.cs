using UnityEngine;

namespace Rcxd
{
	/// <summary>
	/// The mod's sounds, synthesised once, so it ships no audio files. They are played through the game's own SoundController,
	/// so the game's volume settings apply. The blast prefers an enemy's real explosion sound when one is in the race.
	/// </summary>
	internal static class Sfx
	{
		private const int Rate = 44100;

		private static AudioClip click, shatter, pop, boom, motor, thunk, summon;

		// A fixed seed: the same sounds every time.
		private static System.Random rng = new System.Random(1337);

		private static float Noise() => (float)(rng.NextDouble() * 2.0 - 1.0);

		private static AudioClip Make(string name, float seconds, System.Func<float, float> wave)
		{
			int n = Mathf.Max(1, Mathf.RoundToInt(seconds * Rate));
			var data = new float[n];
			for (int i = 0; i < n; i++)
			{
				data[i] = Mathf.Clamp(wave(i / (float)Rate), -1f, 1f);
			}
			AudioClip clip = AudioClip.Create(name, n, 1, Rate, false);
			clip.SetData(data, 0);
			clip.hideFlags = HideFlags.HideAndDontSave;
			return clip;
		}

		/// <summary>A ratchet tick, a quarter turn of the window crank.</summary>
		public static AudioClip Click => click ??= Make("rcxd_click", 0.03f, t => Noise() * Mathf.Exp(-t * 260f) * 0.6f + Mathf.Sin(t * 2f * Mathf.PI * 2400f) * Mathf.Exp(-t * 300f) * 0.4f);

		/// <summary>The toy knocking against closed glass.</summary>
		public static AudioClip Thunk => thunk ??= Make("rcxd_thunk", 0.12f, t => Mathf.Sin(t * 2f * Mathf.PI * 180f) * Mathf.Exp(-t * 40f) * 0.8f + Noise() * Mathf.Exp(-t * 120f) * 0.2f);

		/// <summary>Glass breaking: bright noise with a scatter of tinkles.</summary>
		public static AudioClip Shatter => shatter ??= Make("rcxd_shatter", 0.9f, t =>
		{
			float burst = Noise() * Mathf.Exp(-t * 9f) * 0.7f;
			float tinkle = Mathf.Sin(t * 2f * Mathf.PI * (3200f + 900f * Mathf.Sin(t * 37f))) * Mathf.Exp(-t * 5f) * 0.25f * (Noise() > 0.6f ? 1f : 0.2f);
			return burst + tinkle;
		});

		/// <summary>The RC car shot dead: a small crack.</summary>
		public static AudioClip Pop => pop ??= Make("rcxd_pop", 0.35f, t => Noise() * Mathf.Exp(-t * 18f) * 0.8f + Mathf.Sin(t * 2f * Mathf.PI * 90f) * Mathf.Exp(-t * 14f) * 0.5f);

		/// <summary>The car summoned into its crate: a rising roar of fire, a crackle, and a low thump as it lands.</summary>
		public static AudioClip Summon => summon ??= Make("rcxd_summon", 1.2f, t =>
		{
			float swell = Mathf.Clamp01(t / 0.6f) * Mathf.Exp(-Mathf.Max(0f, t - 0.6f) * 6f);
			float roar = Noise() * swell * 0.55f + Mathf.Sin(t * 2f * Mathf.PI * (70f + 140f * t)) * swell * 0.35f;
			float crackle = Noise() > 0.93f ? Noise() * 0.5f * swell : 0f;
			float land = t > 0.62f ? Mathf.Sin((t - 0.62f) * 2f * Mathf.PI * 60f) * Mathf.Exp(-(t - 0.62f) * 14f) * 0.7f : 0f;
			return roar + crackle + land;
		});

		/// <summary>A blast, if no enemy is around to lend its own.</summary>
		public static AudioClip Boom => boom ??= Make("rcxd_boom", 1.6f, t =>
		{
			float low = Mathf.Sin(t * 2f * Mathf.PI * (55f - 20f * t)) * Mathf.Exp(-t * 2.5f);
			return (low * 0.7f + Noise() * Mathf.Exp(-t * 4f) * 0.6f) * Mathf.Clamp01(t * 200f);
		});

		/// <summary>The little electric motor, looped. Its pitch follows the car's speed.</summary>
		public static AudioClip Motor => motor ??= Make("rcxd_motor", 0.5f, t =>
		{
			// 0.5 s holds whole cycles of 120 Hz and 360 Hz, so the loop has no seam.
			float saw = 2f * ((t * 120f) % 1f) - 1f;
			return saw * 0.25f + Mathf.Sin(t * 2f * Mathf.PI * 360f) * 0.12f;
		});

		public static AudioClip[] One(AudioClip clip) => new[] { clip };
	}
}
