using UnityEngine;

namespace Game.Presentation
{
    /// <summary>
    /// 강한 타격의 짧은 멈춤과 화면 흔들림. 화면이 시뮬레이션을 부르는 시점만 늦추므로 판 결과는 달라지지 않는다.
    /// </summary>
    public sealed class RunImpact
    {
        private const float ShakeSeconds = 0.22f;
        private const float MinStopInterval = 0.25f; // 치명타가 잇따라 터져도 게임이 뚝뚝 끊기지 않게 한다

        private float _stop;
        private float _sinceStop = MinStopInterval;
        private float _lastStop;
        private float _shake;
        private float _strength;

        public bool IsStopped => _stop > 0;
        public Vector2 Offset { get; private set; }

        /// <param name="strength">흔들리는 폭. 무대 픽셀 단위.</param>
        public void Hit(float strength, float stopSeconds)
        {
            var current = _strength * _shake / ShakeSeconds;
            if (strength >= current)
            {
                _strength = strength;
                _shake = ShakeSeconds;
            }

            if (_sinceStop < MinStopInterval && stopSeconds <= _lastStop) return; // 더 강한 타격은 바로 멈춘다
            _stop = _lastStop = stopSeconds;
            _sinceStop = 0;
        }

        public void Update(float deltaTime)
        {
            _stop = Mathf.Max(0, _stop - deltaTime);
            _sinceStop += deltaTime;
            _shake = Mathf.Max(0, _shake - deltaTime);
            Offset = Random.insideUnitCircle.normalized * (_strength * _shake / ShakeSeconds);
        }
    }
}
