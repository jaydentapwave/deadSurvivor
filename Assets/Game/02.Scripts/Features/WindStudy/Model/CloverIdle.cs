using System;
using UnityEngine;

namespace WindStudy
{
    [Serializable]
    public sealed class CloverIdle
    {
        public const int TickRate = 20;
        private const int BlinkLoop = 240;
        private const int Channels = 6;
        [SerializeField] private int[] cycles, offsets, blinks, frames;

        public static CloverIdle Load()
        {
            return JsonUtility.FromJson<CloverIdle>(Resources.Load<TextAsset>("Art/Clover/idle").text);
        }

        // Low two bits encode eyelid state. Multiple ticks can hold the same cel.
        public int Cel(int hero, int tick)
        {
            int step = (tick + offsets[hero]) % cycles[hero];
            int key = step * (frames.Length / Channels) / cycles[hero];
            int eye = 0;
            for (int n = 0; n < 3; n++)
            {
                int age = tick % BlinkLoop - blinks[hero * 3 + n];
                if (age >= 0 && age < 4)
                {
                    eye = age == 0 || age == 3 ? 1 : 2;
                    break;
                }
            }
            return key * 4 + eye;
        }

        public Vector2Int Offset(int cel, int channel)
        {
            int start = (cel / 4) * Channels + channel * 2;
            return new Vector2Int(frames[start], frames[start + 1]);
        }
    }
}
