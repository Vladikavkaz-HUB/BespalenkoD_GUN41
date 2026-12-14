using System;
using System.Collections;
using UnityEngine;

namespace Tactics
{
    public sealed class PlayerController : MonoBehaviour
    {
        private const float MoveDuration = 0.26f;
        public bool IsAnimating { get; private set; }

        internal void Play(Battlefield field, Move move, Action<Move> completed)
        {
            IsAnimating = true;
            StartCoroutine(Animate(field, move, completed));
        }

        private IEnumerator Animate(Battlefield field, Move move, Action<Move> completed)
        {
            Transform unit = field.At(move.From).Unit.transform;
            Vector3 from = unit.position;
            Vector3 to = field.At(move.To).UnitPosition;
            float time = 0f;
            while (time < MoveDuration)
            {
                float fraction = Mathf.SmoothStep(0f, 1f, time / MoveDuration);
                unit.position = Vector3.Lerp(from, to, fraction) + Vector3.up * (0.25f * Mathf.Sin(Mathf.PI * fraction));
                yield return null;
                time += Time.unscaledDeltaTime;
            }

            field.Apply(move);
            IsAnimating = false;
            completed(move);
        }
    }
}
